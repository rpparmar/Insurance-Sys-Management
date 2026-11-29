using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Utility;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace InsuranceSys.Infrastructure.Messaging
{
    /// <summary>
    /// Sends one plain-text message through the SMTP host stored for the agency.
    /// </summary>
    public class SmtpEmailSender : IEmailSender
    {
        #region Fields & Constants

        private readonly ILogger<SmtpEmailSender> _logger;

        #endregion

        #region Constructor

        /// <summary>Creates the sender.</summary>
        public SmtpEmailSender(ILogger<SmtpEmailSender> logger)
        {
            _logger = logger;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Decrypts the stored password and sends one message. The password is not written to the result or the log.
        /// </summary>
        public async Task<MessageSendResult> SendAsync(
            AgencyCommunicationSettingsEntity settings,
            string to,
            string subject,
            string plainTextBody,
            CancellationToken cancellationToken)
        {
            if (settings == null || !CanConnect(settings))
                return MessageSendResult.Failed(Constants.CommunicationMessages.EmailNotConfigured);

            var port = settings.SmtpPort ?? 0;

            string password;
            try
            {
                password = Unprotect(settings.SmtpPassword);
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException or ArgumentException)
            {
                return MessageSendResult.Failed(Constants.CommunicationMessages.EmailSendFailed);
            }

            try
            {
                using var client = new SmtpClient();
                client.Timeout = ResolveTimeoutMilliseconds(settings.ConnectionTimeoutSeconds);
                var socketOptions = settings.UseSsl ? SecureSocketOptions.Auto : SecureSocketOptions.None;
                await client.ConnectAsync(settings.SmtpHost, port, socketOptions, cancellationToken).ConfigureAwait(false);

                if (!string.IsNullOrWhiteSpace(settings.UserName))
                {
                    ICredentials credentials = string.IsNullOrWhiteSpace(settings.Domain)
                        ? new NetworkCredential(settings.UserName, password)
                        : new NetworkCredential(settings.UserName, password, settings.Domain);
                    await client.AuthenticateAsync(credentials, cancellationToken).ConfigureAwait(false);
                }

                var message = new MimeMessage();
                message.From.Add(MailboxAddress.Parse(settings.SendAsAddress));
                message.To.Add(MailboxAddress.Parse(to));
                message.Subject = subject;
                message.Body = new TextPart("plain") { Text = plainTextBody };

                await client.SendAsync(new SendRequest(message), cancellationToken).ConfigureAwait(false);
                await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);
                return MessageSendResult.Succeeded();
            }
            catch (Exception ex) when (IsExpectedSendFailure(ex))
            {
                return MessageSendResult.Failed(Constants.CommunicationMessages.EmailSendFailed);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Settings test email failed.");
                return MessageSendResult.Failed(Constants.CommunicationMessages.EmailSendFailed);
            }
        }

        #endregion

        #region Private Helpers

        /// <summary>Host, port, and from-address are required before a connection is opened.</summary>
        private static bool CanConnect(AgencyCommunicationSettingsEntity? settings)
        {
            return settings != null
                && !string.IsNullOrWhiteSpace(settings.SmtpHost)
                && settings.SmtpPort is >= 1 and <= 65535
                && !string.IsNullOrWhiteSpace(settings.SendAsAddress);
        }

        /// <summary>Uses the saved timeout, or the default when the saved value is missing.</summary>
        private static int ResolveTimeoutMilliseconds(int? timeoutSeconds)
        {
            var seconds = timeoutSeconds is >= 1 and <= 300
                ? timeoutSeconds.Value
                : Constants.CommunicationSettings.DefaultEmailTimeoutSeconds;
            return seconds * 1000;
        }

        /// <summary>Decrypts ciphertext immediately before authentication. An empty value stays empty.</summary>
        private static string Unprotect(string? cipherText)
        {
            if (string.IsNullOrEmpty(cipherText))
                return string.Empty;

            return Cryptography.DecryptUtf16(cipherText);
        }

        /// <summary>Configuration and protocol failures are returned to the page and are not logged.</summary>
        private static bool IsExpectedSendFailure(Exception ex)
        {
            return ex is AuthenticationException
                or SmtpCommandException
                or SmtpProtocolException
                or FormatException
                or IOException
                or SocketException
                or TimeoutException;
        }

        #endregion
    }
}
