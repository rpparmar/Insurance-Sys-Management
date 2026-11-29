using System.Net;
using System.Security.Cryptography;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database.Interface;
using InsuranceSys.Infrastructure.Utility;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>Sends a plain-text email with the agency SMTP settings. The password is decrypted only for the network call.</summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly AgencyGatewaySettingsReader _settings;

    /// <summary>Creates a sender that reads the signed-in agency SMTP row.</summary>
    public SmtpEmailSender(IEFdbContextProvider contextProvider)
    {
        _settings = new AgencyGatewaySettingsReader(contextProvider);
    }

    /// <inheritdoc />
    public async Task<OutboundDeliveryResult> SendAsync(
        string to,
        string subject,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(to) || string.IsNullOrWhiteSpace(subject))
            return OutboundDeliveryResult.Fail("Email is not configured.");

        var snapshot = await _settings.ReadAsync(cancellationToken);
        if (!IsConfigured(snapshot))
            return OutboundDeliveryResult.Fail("Email is not configured.");

        string password;
        try
        {
            password = Cryptography.DecryptUtf16(snapshot!.SmtpPassword!);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return OutboundDeliveryResult.Fail("Email is not configured.");
        }

        if (string.IsNullOrEmpty(password))
            return OutboundDeliveryResult.Fail("Email is not configured.");

        try
        {
            var host = snapshot.SmtpHost ?? string.Empty;
            var fromAddress = snapshot.SendAsAddress ?? string.Empty;
            var port = snapshot.SmtpPort ?? 0;
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(fromAddress));
            message.To.Add(MailboxAddress.Parse(to.Trim()));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = plainTextBody ?? string.Empty };

            using var client = new SmtpClient();
            var timeoutSeconds = snapshot.ConnectionTimeoutSeconds is > 0 and <= 300
                ? snapshot.ConnectionTimeoutSeconds.Value
                : 30;
            client.Timeout = timeoutSeconds * 1000;

            var socketOptions = snapshot.UseSsl
                ? port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

            await client.ConnectAsync(host, port, socketOptions, cancellationToken);
            var credential = string.IsNullOrWhiteSpace(snapshot.Domain)
                ? new NetworkCredential(snapshot.UserName, password)
                : new NetworkCredential(snapshot.UserName, password, snapshot.Domain);
            await client.AuthenticateAsync(credential, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
            return OutboundDeliveryResult.Success();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return OutboundDeliveryResult.Fail("Email could not be sent.");
        }
    }

    private static bool IsConfigured(AgencyGatewaySnapshot? snapshot)
    {
        if (snapshot == null)
            return false;

        return !string.IsNullOrWhiteSpace(snapshot.SmtpHost)
            && snapshot.SmtpPort is > 0 and <= 65535
            && !string.IsNullOrWhiteSpace(snapshot.UserName)
            && !string.IsNullOrWhiteSpace(snapshot.SmtpPassword)
            && !string.IsNullOrWhiteSpace(snapshot.SendAsAddress);
    }
}
