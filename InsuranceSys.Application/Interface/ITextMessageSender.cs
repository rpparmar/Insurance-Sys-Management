using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Sends one plain-text SMS through the agency HTTP gateway.
    /// </summary>
    public interface ITextMessageSender
    {
        /// <summary>
        /// Posts one message to the saved gateway URL.
        /// Returns a failed result without calling HTTP when SMS is disabled or the URL is empty.
        /// Decrypts the stored API key only for that call.
        /// </summary>
        Task<MessageSendResult> SendAsync(
            AgencyCommunicationSettingsEntity settings,
            string toPhone,
            string plainTextBody,
            CancellationToken cancellationToken);
    }
}
