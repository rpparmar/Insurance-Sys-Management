namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// SMTP fields for the settings page. <see cref="Password"/> is only the value just posted;
    /// a read always leaves it empty.
    /// </summary>
    public sealed class AgencyEmailSettingsDto
    {
        /// <summary>SMTP host name.</summary>
        public string SmtpHost { get; init; } = string.Empty;

        /// <summary>SMTP port, or null when the agency has not saved one.</summary>
        public int? SmtpPort { get; init; }

        /// <summary>SMTP account user name.</summary>
        public string UserName { get; init; } = string.Empty;

        /// <summary>Posted SMTP password. Empty means keep the stored ciphertext.</summary>
        public string Password { get; init; } = string.Empty;

        /// <summary>Connection timeout in seconds.</summary>
        public int? ConnectionTimeoutSeconds { get; init; }

        /// <summary>Optional SMTP authentication domain.</summary>
        public string Domain { get; init; } = string.Empty;

        /// <summary>When true, the SMTP connection uses SSL or STARTTLS.</summary>
        public bool UseSsl { get; init; }

        /// <summary>From address used for agency mail.</summary>
        public string SendAsAddress { get; init; } = string.Empty;

        /// <summary>Optional reporting recipients stored with the gateway.</summary>
        public string ReportingEmailAddress { get; init; } = string.Empty;
    }
}
