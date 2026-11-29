namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// SMS gateway fields for the settings page. <see cref="ApiKey"/> is only the value just posted;
    /// a read always leaves it empty.
    /// </summary>
    public sealed class AgencySmsSettingsDto
    {
        /// <summary>When false, a test SMS is refused before any HTTP call.</summary>
        public bool SmsEnabled { get; init; }

        /// <summary>HTTPS address of the agency SMS gateway.</summary>
        public string SmsGatewayUrl { get; init; } = string.Empty;

        /// <summary>Sender id presented to the SMS gateway.</summary>
        public string SmsSenderId { get; init; } = string.Empty;

        /// <summary>Posted SMS API key. Empty means keep the stored ciphertext.</summary>
        public string ApiKey { get; init; } = string.Empty;
    }
}
