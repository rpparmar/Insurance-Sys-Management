using System.Net.Http.Json;
using System.Security.Cryptography;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database.Interface;
using InsuranceSys.Infrastructure.Utility;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Sends a plain-text SMS with one HTTP POST to the agency gateway.
/// The API key is decrypted only for the request header and is not logged.
/// </summary>
public sealed class HttpTextMessageSender : ITextMessageSender
{
    /// <summary>Named HTTP client used for the agency SMS gateway.</summary>
    public const string HttpClientName = "AgencySmsGateway";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AgencyGatewaySettingsReader _settings;

    /// <summary>Creates a sender that reads the signed-in agency SMS row.</summary>
    public HttpTextMessageSender(IHttpClientFactory httpClientFactory, IEFdbContextProvider contextProvider)
    {
        _httpClientFactory = httpClientFactory;
        _settings = new AgencyGatewaySettingsReader(contextProvider);
    }

    /// <inheritdoc />
    public async Task<OutboundDeliveryResult> SendAsync(
        string toPhone,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(toPhone))
            return OutboundDeliveryResult.Fail("SMS is not configured.");

        var snapshot = await _settings.ReadAsync(cancellationToken);
        if (snapshot is not { SmsEnabled: true } || string.IsNullOrWhiteSpace(snapshot.SmsGatewayUrl))
            return OutboundDeliveryResult.Fail("SMS is not configured.");

        if (!Uri.TryCreate(snapshot.SmsGatewayUrl.Trim(), UriKind.Absolute, out var gateway)
            || (gateway.Scheme != Uri.UriSchemeHttps && gateway.Scheme != Uri.UriSchemeHttp)
            || string.IsNullOrWhiteSpace(snapshot.SmsSenderId)
            || string.IsNullOrWhiteSpace(snapshot.SmsApiKeyProtected))
        {
            return OutboundDeliveryResult.Fail("SMS is not configured.");
        }

        string apiKey;
        try
        {
            apiKey = Cryptography.DecryptUtf16(snapshot.SmsApiKeyProtected);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return OutboundDeliveryResult.Fail("SMS is not configured.");
        }

        if (string.IsNullOrEmpty(apiKey))
            return OutboundDeliveryResult.Fail("SMS is not configured.");

        try
        {
            var client = _httpClientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, gateway)
            {
                Content = JsonContent.Create(new Dictionary<string, string>
                {
                    ["sender"] = snapshot.SmsSenderId.Trim(),
                    ["to"] = toPhone,
                    ["text"] = plainTextBody ?? string.Empty
                })
            };
            request.Headers.TryAddWithoutValidation("X-Api-Key", apiKey);

            using var response = await client.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode
                ? OutboundDeliveryResult.Success()
                : OutboundDeliveryResult.Fail("SMS could not be sent.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OutboundDeliveryResult.Fail("SMS could not be sent.");
        }
    }
}
