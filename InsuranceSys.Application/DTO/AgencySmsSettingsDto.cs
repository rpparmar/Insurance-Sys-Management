namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// SMS gateway fields for the settings page. Secret values are only the ones just posted;
    /// a read always leaves them empty.
    /// </summary>
    public sealed class AgencySmsSettingsDto
    {
        /// <summary>When false, a test SMS is refused before any HTTP call.</summary>
        public bool SmsEnabled { get; init; }

        /// <summary>Stable provider key. Empty reads as generic.</summary>
        public string ProviderKey { get; init; } = "generic";

        /// <summary>HTTPS address of the agency SMS gateway. Used by the generic provider.</summary>
        public string SmsGatewayUrl { get; init; } = string.Empty;

        /// <summary>Sender id presented to the SMS gateway.</summary>
        public string SmsSenderId { get; init; } = string.Empty;

        /// <summary>Posted SMS API key. Empty means keep the stored ciphertext.</summary>
        public string ApiKey { get; init; } = string.Empty;

        /// <summary>True when a generic API key is already stored.</summary>
        public bool HasSavedApiKey { get; init; }

        /// <summary>Posted provider fields. Secret values that are blank keep the stored value.</summary>
        public Dictionary<string, string> ProviderFields { get; init; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Secret field names that already have a stored value.</summary>
        public HashSet<string> SavedSecretFields { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
