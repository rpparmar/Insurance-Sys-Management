namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// The tenant gateway row returned to the settings page, with both secrets cleared.
    /// </summary>
    public sealed class AgencyCommunicationSettingsDto
    {
        /// <summary>Saved SMTP fields. The password is always empty.</summary>
        public AgencyEmailSettingsDto Email { get; init; } = new();

        /// <summary>Saved SMS fields. The API key is always empty.</summary>
        public AgencySmsSettingsDto Sms { get; init; } = new();

        /// <summary>Saved WhatsApp fields. Secrets are always empty.</summary>
        public AgencyWhatsAppSettingsDto WhatsApp { get; init; } = new();

        /// <summary>When true, the automatic daily run may send for this agency.</summary>
        public bool AutoSendEnabled { get; init; }

        /// <summary>Saved templates for the agency.</summary>
        public IReadOnlyList<AgencyMessageTemplateDto> Templates { get; init; } = [];
    }
}
