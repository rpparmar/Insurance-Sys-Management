namespace InsuranceSys.Application.Interface;

/// <summary>Sends one plain-text email through the signed-in agency SMTP gateway.</summary>
public interface IEmailSender
{
    /// <summary>
    /// Sends a plain-text message. Returns a failed result when SMTP is not configured or the send fails.
    /// Does not throw for a failed delivery.
    /// </summary>
    Task<DTO.OutboundDeliveryResult> SendAsync(
        string to,
        string subject,
        string plainTextBody,
        CancellationToken cancellationToken = default);
}
