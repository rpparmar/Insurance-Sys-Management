using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface
{
    /// <summary>
    /// Reads and stores the single email, SMS, and WhatsApp gateway row in the current tenant database.
    /// </summary>
    public interface IAgencyCommunicationSettingsService
    {
        #region Contract

        /// <summary>
        /// Returns the saved row with secrets replaced by empty strings.
        /// Returns an empty model when the tenant has no row yet.
        /// </summary>
        Task<AgencyCommunicationSettingsDto> GetAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Stores SMTP fields. A blank password keeps the ciphertext already stored.
        /// </summary>
        Task SaveEmailAsync(AgencyEmailSettingsDto email, CancellationToken cancellationToken);

        /// <summary>
        /// Stores SMS fields. A blank API key or secret keeps the ciphertext already stored.
        /// </summary>
        Task SaveSmsAsync(AgencySmsSettingsDto sms, CancellationToken cancellationToken);

        /// <summary>
        /// Stores WhatsApp fields. A blank secret keeps the ciphertext already stored.
        /// </summary>
        Task SaveWhatsAppAsync(AgencyWhatsAppSettingsDto whatsApp, CancellationToken cancellationToken);

        /// <summary>Stores the agency automatic-send switch.</summary>
        Task SaveAutoSendAsync(bool autoSendEnabled, CancellationToken cancellationToken);

        /// <summary>Inserts or updates one template after token validation.</summary>
        Task<string?> SaveTemplateAsync(AgencyMessageTemplateDto template, CancellationToken cancellationToken);

        /// <summary>Turns one template on or off.</summary>
        Task SetTemplateActiveAsync(int templateId, bool isActive, CancellationToken cancellationToken);

        /// <summary>
        /// Sends one settings-test email with the saved SMTP settings.
        /// </summary>
        Task<MessageSendResult> SendTestEmailAsync(string to, CancellationToken cancellationToken);

        /// <summary>
        /// Sends one settings-test SMS with the saved SMS settings.
        /// Generic gateways keep the previous free-text test.
        /// </summary>
        Task<MessageSendResult> SendTestSmsAsync(string toPhone, CancellationToken cancellationToken);

        /// <summary>Sends one settings-test SMS using the selected occasion template when the provider needs one.</summary>
        Task<MessageSendResult> SendTestSmsAsync(string toPhone, string? occasion, CancellationToken cancellationToken);

        /// <summary>Sends one settings-test WhatsApp message using the selected occasion template.</summary>
        Task<MessageSendResult> SendTestWhatsAppAsync(string toPhone, string occasion, CancellationToken cancellationToken);

        #endregion
    }
}
