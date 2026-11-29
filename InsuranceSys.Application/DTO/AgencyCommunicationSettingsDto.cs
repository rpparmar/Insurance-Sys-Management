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
    }
}
