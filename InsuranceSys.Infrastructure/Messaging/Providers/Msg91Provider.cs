using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Messaging.Providers;

/// <summary>
/// MSG91 SMS Flow API and WhatsApp template API.
/// SMS: POST https://control.msg91.com/api/v5/flow with authkey.
/// WhatsApp: POST https://control.msg91.com/api/v5/whatsapp/whatsapp-outbound-message/bulk/.
/// </summary>
public sealed class Msg91Provider : IMessagingProvider
{
    private static readonly HashSet<NotificationChannel> Channels =
        [NotificationChannel.Sms, NotificationChannel.WhatsApp];

    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "control.msg91.com"
    };

    private static readonly Uri SmsEndpoint = new("https://control.msg91.com/api/v5/flow");
    private static readonly Uri WhatsAppEndpoint = new("https://control.msg91.com/api/v5/whatsapp/whatsapp-outbound-message/bulk/");

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<MessagingOptions> _options;
    private readonly ILogger<Msg91Provider> _logger;

    /// <summary>Creates the MSG91 adapter.</summary>
    public Msg91Provider(
        IHttpClientFactory httpClientFactory,
        IOptions<MessagingOptions> options,
        ILogger<Msg91Provider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public string ProviderKey => Constants.CommunicationSettings.Msg91ProviderKey;

    /// <inheritdoc />
    public string DisplayName => "MSG91";

    /// <inheritdoc />
    public IReadOnlySet<NotificationChannel> SupportedChannels => Channels;

    /// <inheritdoc />
    public IReadOnlyList<ProviderFieldDescriptor> ConfigFields { get; } =
    [
        new ProviderFieldDescriptor
        {
            Name = "authKey",
            Label = "Auth Key",
            IsSecret = true,
            IsRequired = true,
            HelpText = "MSG91 authkey. Leave blank to keep the saved key."
        },
        new ProviderFieldDescriptor
        {
            Name = "language",
            Label = "WhatsApp language",
            HelpText = "WhatsApp template language code. Default en."
        }
    ];

    /// <inheritdoc />
    public async Task<ProviderSendResult> SendAsync(ProviderSendRequest request, CancellationToken cancellationToken)
    {
        var authKey = Read(request, "authKey");
        if (string.IsNullOrWhiteSpace(authKey) || authKey.Contains('\r') || authKey.Contains('\n'))
            return Fail(request, "not_configured", ChannelFailed(request.Channel), false);

        if (string.IsNullOrWhiteSpace(request.ProviderTemplateId))
            return Fail(request, "template_required", Constants.CommunicationMessages.ProviderTemplateRequired, false);

        var endpoint = request.Channel == NotificationChannel.WhatsApp ? WhatsAppEndpoint : SmsEndpoint;
        if (!await OutboundGatewayGuard.IsAllowedFixedHostAsync(endpoint, AllowedHosts, cancellationToken).ConfigureAwait(false))
            return Fail(request, "gateway_not_allowed", Constants.CommunicationMessages.SmsGatewayNotAllowed, false);

        var recipient = FormatRecipient(request.Recipient);
        object payload = request.Channel == NotificationChannel.WhatsApp
            ? BuildWhatsAppPayload(request, recipient)
            : BuildSmsPayload(request, recipient);

        try
        {
            var client = _httpClientFactory.CreateClient(Constants.CommunicationSettings.MessagingHttpClientName);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
            httpRequest.Headers.TryAddWithoutValidation("authkey", authKey);
            httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return ParseResponse(request, response.IsSuccessStatusCode, (int)response.StatusCode, body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Fail(request, "timeout", ChannelFailed(request.Channel), true);
        }
        catch (HttpRequestException)
        {
            return Fail(request, "http_error", ChannelFailed(request.Channel), true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                "Provider {ProviderKey} channel {Channel} agency {AgencyId} failed with {ErrorCode}.",
                ProviderKey,
                request.Channel,
                request.AgencyId,
                ex.GetType().Name);
            return Fail(request, "send_failed", ChannelFailed(request.Channel), true);
        }
    }

    private Dictionary<string, object?> BuildSmsPayload(ProviderSendRequest request, string recipient)
    {
        var row = new Dictionary<string, object?> { ["mobiles"] = recipient };
        for (var index = 0; index < request.OrderedVariables.Count; index++)
            row["VAR" + (index + 1)] = request.OrderedVariables[index];

        return new Dictionary<string, object?>
        {
            ["template_id"] = request.ProviderTemplateId,
            ["recipients"] = new[] { row }
        };
    }

    private Dictionary<string, object?> BuildWhatsAppPayload(ProviderSendRequest request, string recipient)
    {
        var language = Read(request, "language");
        if (string.IsNullOrWhiteSpace(language))
            language = "en";

        var components = new Dictionary<string, object?>();
        for (var index = 0; index < request.OrderedVariables.Count; index++)
        {
            components["body_" + (index + 1)] = new Dictionary<string, string>
            {
                ["type"] = "text",
                ["value"] = request.OrderedVariables[index]
            };
        }

        return new Dictionary<string, object?>
        {
            ["integrated_number"] = request.SenderId,
            ["content_type"] = "template",
            ["payload"] = new Dictionary<string, object?>
            {
                ["type"] = "template",
                ["template"] = new Dictionary<string, object?>
                {
                    ["name"] = request.ProviderTemplateId,
                    ["language"] = new Dictionary<string, string>
                    {
                        ["code"] = language,
                        ["policy"] = "deterministic"
                    },
                    ["to_and_components"] = new[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["to"] = new[] { recipient },
                            ["components"] = components
                        }
                    }
                }
            }
        };
    }

    private ProviderSendResult ParseResponse(ProviderSendRequest request, bool httpSuccess, int statusCode, string body)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            var root = document.RootElement;
            if (request.Channel == NotificationChannel.Sms)
            {
                var type = root.TryGetProperty("type", out var typeElement) ? typeElement.GetString() : null;
                var message = root.TryGetProperty("message", out var messageElement) ? messageElement.GetString() : null;
                if (httpSuccess && string.Equals(type, "success", StringComparison.OrdinalIgnoreCase))
                    return ProviderSendResult.Succeeded(message);

                var retryable = statusCode >= 500 || statusCode == 429;
                return Fail(request, type ?? statusCode.ToString(), ChannelFailed(request.Channel), retryable);
            }

            var status = root.TryGetProperty("status", out var statusElement) ? statusElement.GetString() : null;
            var hasError = root.TryGetProperty("hasError", out var hasErrorElement) && hasErrorElement.ValueKind == JsonValueKind.True;
            var requestId = root.TryGetProperty("request_id", out var requestIdElement) ? requestIdElement.GetString() : null;
            if (httpSuccess && !hasError && string.Equals(status, "success", StringComparison.OrdinalIgnoreCase))
                return ProviderSendResult.Succeeded(requestId);

            var whatsAppRetryable = statusCode >= 500 || statusCode == 429;
            return Fail(request, status ?? statusCode.ToString(), ChannelFailed(request.Channel), whatsAppRetryable);
        }
        catch (JsonException)
        {
            return Fail(request, "invalid_response", ChannelFailed(request.Channel), httpSuccess);
        }
    }

    private string FormatRecipient(string recipient)
    {
        var tenDigit = ReminderAddressRules.NormalizeTenDigitPhone(recipient) ?? recipient;
        var country = string.IsNullOrWhiteSpace(_options.Value.DefaultCountryCode)
            ? Constants.CommunicationSettings.DefaultCountryCode
            : _options.Value.DefaultCountryCode;
        return tenDigit.StartsWith(country, StringComparison.Ordinal) ? tenDigit : country + tenDigit;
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

    private static string ChannelFailed(NotificationChannel channel)
        => channel == NotificationChannel.WhatsApp
            ? Constants.CommunicationMessages.WhatsAppSendFailed
            : Constants.CommunicationMessages.SmsSendFailed;

    private static string Read(ProviderSendRequest request, string name)
        => request.ProviderConfig.TryGetValue(name, out var value) ? value : string.Empty;
}
