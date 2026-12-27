using System.Net.Http.Json;
using System.Text.Json.Serialization;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Messaging.Providers;

/// <summary>
/// Existing agency JSON SMS gateway. Request shape matches the previous HttpTextMessageSender.
/// </summary>
public sealed class GenericJsonGatewayProvider : IMessagingProvider
{
    private static readonly HashSet<NotificationChannel> Channels = [NotificationChannel.Sms];

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GenericJsonGatewayProvider> _logger;

    /// <summary>Creates the generic adapter.</summary>
    public GenericJsonGatewayProvider(
        IHttpClientFactory httpClientFactory,
        ILogger<GenericJsonGatewayProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public string ProviderKey => Constants.CommunicationSettings.GenericProviderKey;

    /// <inheritdoc />
    public string DisplayName => "Generic JSON gateway";

    /// <inheritdoc />
    public IReadOnlySet<NotificationChannel> SupportedChannels => Channels;

    /// <inheritdoc />
    public IReadOnlyList<ProviderFieldDescriptor> ConfigFields { get; } =
    [
        new ProviderFieldDescriptor
        {
            Name = "gatewayUrl",
            Label = "SMS Gateway URL",
            IsRequired = true,
            HelpText = "HTTPS address of the agency SMS gateway."
        },
        new ProviderFieldDescriptor
        {
            Name = "apiKey",
            Label = "API Key",
            IsSecret = true,
            IsRequired = true,
            HelpText = "Leave blank to keep the saved key."
        }
    ];

    /// <inheritdoc />
    public async Task<ProviderSendResult> SendAsync(ProviderSendRequest request, CancellationToken cancellationToken)
    {
        var gatewayUrl = Read(request, "gatewayUrl");
        if (string.IsNullOrWhiteSpace(gatewayUrl))
            return ProviderSendResult.Failed("not_configured", Constants.CommunicationMessages.SmsNotConfigured, false);

        if (!Uri.TryCreate(gatewayUrl.Trim(), UriKind.Absolute, out var gateway)
            || !await OutboundGatewayGuard.IsAllowedGatewayAsync(gateway, cancellationToken).ConfigureAwait(false))
        {
            return ProviderSendResult.Failed("gateway_not_allowed", Constants.CommunicationMessages.SmsGatewayNotAllowed, false);
        }

        var apiKey = Read(request, "apiKey");
        if (apiKey.Contains('\r') || apiKey.Contains('\n'))
            return ProviderSendResult.Failed("invalid_key", Constants.CommunicationMessages.SmsSendFailed, false);

        try
        {
            var client = _httpClientFactory.CreateClient(Constants.CommunicationSettings.MessagingHttpClientName);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, gateway);
            httpRequest.Headers.TryAddWithoutValidation(Constants.CommunicationSettings.SmsApiKeyHeaderName, apiKey);
            httpRequest.Content = JsonContent.Create(new SmsGatewayPayload
            {
                Sender = request.SenderId ?? string.Empty,
                To = request.Recipient,
                Text = request.RenderedText
            });

            using var response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Provider {ProviderKey} channel {Channel} agency {AgencyId} failed with {ErrorCode}.",
                    ProviderKey,
                    request.Channel,
                    request.AgencyId,
                    ((int)response.StatusCode).ToString());
                return ProviderSendResult.Failed("http_error", Constants.CommunicationMessages.SmsSendFailed, true);
            }

            return ProviderSendResult.Succeeded(null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ProviderSendResult.Failed("timeout", Constants.CommunicationMessages.SmsSendFailed, true);
        }
        catch (HttpRequestException)
        {
            return ProviderSendResult.Failed("http_error", Constants.CommunicationMessages.SmsSendFailed, true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                "Provider {ProviderKey} channel {Channel} agency {AgencyId} failed with {ErrorCode}.",
                ProviderKey,
                request.Channel,
                request.AgencyId,
                ex.GetType().Name);
            return ProviderSendResult.Failed("send_failed", Constants.CommunicationMessages.SmsSendFailed, true);
        }
    }

    private static string Read(ProviderSendRequest request, string name)
        => request.ProviderConfig.TryGetValue(name, out var value) ? value : string.Empty;

    /// <summary>JSON body posted to the agency SMS gateway.</summary>
    private sealed class SmsGatewayPayload
    {
        [JsonPropertyName("sender")]
        public string Sender { get; init; } = string.Empty;

        [JsonPropertyName("to")]
        public string To { get; init; } = string.Empty;

        [JsonPropertyName("text")]
        public string Text { get; init; } = string.Empty;
    }
}
