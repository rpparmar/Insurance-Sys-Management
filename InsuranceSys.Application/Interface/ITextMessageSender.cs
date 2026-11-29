namespace InsuranceSys.Application.Interface;

/// <summary>Sends one plain-text SMS through the signed-in agency SMS gateway.</summary>
public interface ITextMessageSender
{
    /// <summary>
    /// Sends a plain-text message. Returns a failed result when SMS is disabled, the gateway URL is empty, or the send fails.
    /// Does not throw for a failed delivery.
    /// </summary>
    Task<DTO.OutboundDeliveryResult> SendAsync(
        string toPhone,
        string plainTextBody,
        CancellationToken cancellationToken = default);
}
