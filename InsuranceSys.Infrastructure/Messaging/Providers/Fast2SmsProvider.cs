using System.Text;
using System.Text.Json;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Messaging.Providers;

/// <summary>
/// Fast2SMS DLT route. POST https://www.fast2sms.com/dev/bulkV2 with authorization header,
/// route=dlt, sender_id, message (Message ID), variables_values, and 10-digit numbers.
/// </summary>
public sealed class Fast2SmsProvider : IMessagingProvider
{
    private static readonly HashSet<NotificationChannel> Channels = [NotificationChannel.Sms];

    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "www.fast2sms.com"
    };

    private static readonly Uri Endpoint = new("https://www.fast2sms.com/dev/bulkV2");

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<Fast2SmsProvider> _logger;

    /// <summary>Creates the Fast2SMS adapter.</summary>
    public Fast2SmsProvider(IHttpClientFactory httpClientFactory, ILogger<Fast2SmsProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public string ProviderKey => Constants.CommunicationSettings.Fast2SmsProviderKey;

    /// <inheritdoc />
    public string DisplayName => "Fast2SMS";

    /// <inheritdoc />
    public IReadOnlySet<NotificationChannel> SupportedChannels => Channels;

    /// <inheritdoc />
    public IReadOnlyList<ProviderFieldDescriptor> ConfigFields { get; } =
    [
        new ProviderFieldDescriptor
        {
            Name = "apiKey",
            Label = "API Key",
            IsSecret = true,
            IsRequired = true,
            HelpText = "Fast2SMS authorization key. Leave blank to keep the saved key."
        }
    ];

    /// <inheritdoc />
    public async Task<ProviderSendResult> SendAsync(ProviderSendRequest request, CancellationToken cancellationToken)
    {
        var apiKey = Read(request, "apiKey");
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains('\r') || apiKey.Contains('\n'))
            return Fail(request, "not_configured", Constants.CommunicationMessages.SmsNotConfigured, false);

        if (string.IsNullOrWhiteSpace(request.ProviderTemplateId))
            return Fail(request, "template_required", Constants.CommunicationMessages.ProviderTemplateRequired, false);

        if (!await OutboundGatewayGuard.IsAllowedFixedHostAsync(Endpoint, AllowedHosts, cancellationToken).ConfigureAwait(false))
            return Fail(request, "gateway_not_allowed", Constants.CommunicationMessages.SmsGatewayNotAllowed, false);

        var number = ReminderAddressRules.NormalizeTenDigitPhone(request.Recipient) ?? request.Recipient;
        var payload = new Dictionary<string, string>
        {
            ["route"] = "dlt",
            ["sender_id"] = request.SenderId ?? string.Empty,
            ["message"] = request.ProviderTemplateId,
            ["variables_values"] = string.Join('|', request.OrderedVariables),
            ["numbers"] = number
        };

        try
        {
            var client = _httpClientFactory.CreateClient(Constants.CommunicationSettings.MessagingHttpClientName);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, Endpoint);
            httpRequest.Headers.TryAddWithoutValidation("authorization", apiKey);
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return ParseResponse(request, response.IsSuccessStatusCode, (int)response.StatusCode, body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Fail(request, "timeout", Constants.CommunicationMessages.SmsSendFailed, true);
        }
        catch (HttpRequestException)
        {
            return Fail(request, "http_error", Constants.CommunicationMessages.SmsSendFailed, true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                "Provider {ProviderKey} channel {Channel} agency {AgencyId} failed with {ErrorCode}.",
                ProviderKey,
                request.Channel,
                request.AgencyId,
                ex.GetType().Name);
            return Fail(request, "send_failed", Constants.CommunicationMessages.SmsSendFailed, true);
        }
    }

    private ProviderSendResult ParseResponse(ProviderSendRequest request, bool httpSuccess, int statusCode, string body)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            var root = document.RootElement;
            var accepted = root.TryGetProperty("return", out var returnElement)
                && returnElement.ValueKind == JsonValueKind.True;
            var requestId = root.TryGetProperty("request_id", out var requestIdElement)
                ? requestIdElement.GetString()
                : null;
            if (accepted)
                return ProviderSendResult.Succeeded(requestId);

            var status = root.TryGetProperty("status_code", out var statusElement)
                ? statusElement.ToString()
                : statusCode.ToString();
            var retryable = statusCode >= 500 || statusCode == 429 || status == "416";
            return Fail(request, status, Constants.CommunicationMessages.SmsSendFailed, retryable);
        }
        catch (JsonException)
        {
            return Fail(request, "invalid_response", Constants.CommunicationMessages.SmsSendFailed, httpSuccess);
        }
    }

    private ProviderSendResult Fail(ProviderSendRequest request, string errorCode, string message, bool retryable)
    {
        _logger.LogWarning(
            "Provider {ProviderKey} channel {Channel} agency {AgencyId} failed with {ErrorCode}.",
            ProviderKey,
            request.Channel,
            request.AgencyId,
            errorCode);
        return ProviderSendResult.Failed(errorCode, message, retryable);
    }

    private static string Read(ProviderSendRequest request, string name)
        => request.ProviderConfig.TryGetValue(name, out var value) ? value : string.Empty;
}
