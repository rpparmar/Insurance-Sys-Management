using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Messaging
{
    /// <summary>
    /// Posts one plain-text SMS to the agency gateway. Disabled or empty settings never open a connection.
    /// </summary>
    public class HttpTextMessageSender : ITextMessageSender
    {
        #region Fields & Constants

        private readonly HttpClient _httpClient;
        private readonly ILogger<HttpTextMessageSender> _logger;

        #endregion

        #region Constructor

        /// <summary>Creates the sender with a client that does not follow redirects.</summary>
        public HttpTextMessageSender(HttpClient httpClient, ILogger<HttpTextMessageSender> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Posts sender, recipient, and text. The API key is decrypted only for the request header.
        /// </summary>
        public async Task<MessageSendResult> SendAsync(
            AgencyCommunicationSettingsEntity settings,
            string toPhone,
            string plainTextBody,
            CancellationToken cancellationToken)
        {
            if (settings == null || !settings.SmsEnabled || string.IsNullOrWhiteSpace(settings.SmsGatewayUrl))
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsNotConfigured);

            if (!Uri.TryCreate(settings.SmsGatewayUrl.Trim(), UriKind.Absolute, out var gateway)
                || !await IsAllowedGatewayAsync(gateway, cancellationToken).ConfigureAwait(false))
            {
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsGatewayNotAllowed);
            }

            string apiKey;
            try
            {
                apiKey = Unprotect(settings.SmsApiKeyProtected);
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException or ArgumentException)
            {
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);
            }

            if (apiKey.Contains('\r') || apiKey.Contains('\n'))
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, gateway);
                request.Headers.TryAddWithoutValidation(Constants.CommunicationSettings.SmsApiKeyHeaderName, apiKey);
                request.Content = JsonContent.Create(new SmsGatewayPayload
                {
                    Sender = settings.SmsSenderId ?? string.Empty,
                    To = toPhone,
                    Text = plainTextBody
                });

                using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                    return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);

                return MessageSendResult.Succeeded();
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);
            }
            catch (HttpRequestException)
            {
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Settings test SMS failed.");
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);
            }
        }

        #endregion

        #region Private Helpers

        /// <summary>Decrypts ciphertext immediately before the POST. An empty value stays empty.</summary>
        private static string Unprotect(string? cipherText)
        {
            if (string.IsNullOrEmpty(cipherText))
                return string.Empty;

            return Cryptography.DecryptUtf16(cipherText);
        }

        /// <summary>
        /// Accepts only an absolute HTTPS URL with no credentials whose host resolves to public addresses.
        /// </summary>
        private static async Task<bool> IsAllowedGatewayAsync(Uri gateway, CancellationToken cancellationToken)
        {
            if (!string.Equals(gateway.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrEmpty(gateway.UserInfo)
                || string.IsNullOrWhiteSpace(gateway.IdnHost))
            {
                return false;
            }

            if (IPAddress.TryParse(gateway.IdnHost, out var literal))
                return !IsBlockedAddress(literal);

            IPAddress[] addresses;
            try
            {
                addresses = await Dns.GetHostAddressesAsync(gateway.IdnHost, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SocketException or ArgumentException)
            {
                return false;
            }

            return addresses.Length > 0 && addresses.All(address => !IsBlockedAddress(address));
        }

        /// <summary>Rejects loopback, link-local, private, and other non-public addresses.</summary>
        private static bool IsBlockedAddress(IPAddress address)
        {
            if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
                return true;

            if (address.IsIPv4MappedToIPv6)
                address = address.MapToIPv4();

            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast)
                    return true;

                var bytes = address.GetAddressBytes();
                return (bytes[0] & 0xFE) == 0xFC;
            }

            var ipv4 = address.GetAddressBytes();
            if (ipv4.Length != 4)
                return true;

            return ipv4[0] == 0
                || ipv4[0] == 10
                || ipv4[0] == 127
                || (ipv4[0] == 100 && ipv4[1] >= 64 && ipv4[1] <= 127)
                || (ipv4[0] == 169 && ipv4[1] == 254)
                || (ipv4[0] == 172 && ipv4[1] >= 16 && ipv4[1] <= 31)
                || (ipv4[0] == 192 && ipv4[1] == 168)
                || (ipv4[0] == 192 && ipv4[1] == 0 && ipv4[2] == 0)
                || (ipv4[0] == 192 && ipv4[1] == 0 && ipv4[2] == 2)
                || ipv4[0] >= 224;
        }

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

        #endregion
    }
}
