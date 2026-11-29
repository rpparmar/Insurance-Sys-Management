using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Sends one plain-text email through the agency SMTP gateway.
    /// </summary>
    public interface IEmailSender
    {
        /// <summary>
        /// Connects to the host on <paramref name="settings"/> and sends one message.
        /// Decrypts the stored SMTP password only for the network call.
        /// </summary>
        Task<MessageSendResult> SendAsync(
            AgencyCommunicationSettingsEntity settings,
            string to,
            string subject,
            string plainTextBody,
            CancellationToken cancellationToken);
    }
}
