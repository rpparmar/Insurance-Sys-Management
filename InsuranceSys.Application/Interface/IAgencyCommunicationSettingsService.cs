using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Reads and stores the single email and SMS gateway row in the current tenant database.
    /// </summary>
    public interface IAgencyCommunicationSettingsService
    {
        #region Contract

        /// <summary>
        /// Returns the saved row with the SMTP password and SMS API key replaced by empty strings.
        /// Returns an empty model when the tenant has no row yet.
        /// </summary>
        Task<AgencyCommunicationSettingsDto> GetAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Stores SMTP fields. A blank password keeps the ciphertext already stored.
        /// </summary>
        Task SaveEmailAsync(AgencyEmailSettingsDto email, CancellationToken cancellationToken);

        /// <summary>
        /// Stores SMS fields. A blank API key keeps the ciphertext already stored.
        /// </summary>
        Task SaveSmsAsync(AgencySmsSettingsDto sms, CancellationToken cancellationToken);

        /// <summary>
        /// Sends one settings-test email with the saved SMTP settings.
        /// </summary>
        Task<MessageSendResult> SendTestEmailAsync(string to, CancellationToken cancellationToken);

        /// <summary>
        /// Sends one settings-test SMS with the saved SMS settings.
        /// </summary>
        Task<MessageSendResult> SendTestSmsAsync(string toPhone, CancellationToken cancellationToken);

        #endregion
    }
}
