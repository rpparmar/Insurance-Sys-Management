using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// One email and SMS gateway row stored in a tenant database.
    /// Password and API key properties hold ciphertext only.
    /// </summary>
    public class AgencyCommunicationSettingsEntity
    {
        /// <summary>Identity key for the single settings row.</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AgencyCommunicationSettingsId { get; set; }

        /// <summary>SMTP host name configured by the agency.</summary>
        public string SmtpHost { get; set; } = string.Empty;

        /// <summary>SMTP port. Null until the agency saves a port.</summary>
        public int? SmtpPort { get; set; }

        /// <summary>SMTP account user name.</summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>AES ciphertext of the SMTP password. Never plaintext.</summary>
        public string SmtpPassword { get; set; } = string.Empty;

        /// <summary>SMTP connection timeout in seconds.</summary>
        public int? ConnectionTimeoutSeconds { get; set; }

        /// <summary>Optional SMTP authentication domain.</summary>
        public string Domain { get; set; } = string.Empty;

        /// <summary>When true, the SMTP connection uses SSL or STARTTLS.</summary>
        public bool UseSsl { get; set; }

        /// <summary>From address used when the agency sends mail.</summary>
        public string SendAsAddress { get; set; } = string.Empty;

        /// <summary>Optional reporting recipients stored with the gateway settings.</summary>
        public string ReportingEmailAddress { get; set; } = string.Empty;

        /// <summary>When false, SMS sends are refused before any HTTP call.</summary>
        public bool SmsEnabled { get; set; }

        /// <summary>HTTPS address of the agency SMS gateway.</summary>
        public string SmsGatewayUrl { get; set; } = string.Empty;

        /// <summary>Sender id presented to the SMS gateway.</summary>
        public string SmsSenderId { get; set; } = string.Empty;

        /// <summary>AES ciphertext of the SMS API key. Never plaintext.</summary>
        public string SmsApiKeyProtected { get; set; } = string.Empty;

        /// <summary>Stable SMS provider key. Existing rows read as generic.</summary>
        public string SmsProviderKey { get; set; } = "generic";

        /// <summary>AES ciphertext of SMS provider fields that are not the legacy URL and API key.</summary>
        public string? SmsProviderConfigProtected { get; set; }

        /// <summary>When false, WhatsApp sends are refused before any HTTP call.</summary>
        public bool WhatsAppEnabled { get; set; }

        /// <summary>Stable WhatsApp provider key. Null until the agency saves one.</summary>
        public string? WhatsAppProviderKey { get; set; }

        /// <summary>WhatsApp sender id or integrated number.</summary>
        public string? WhatsAppSenderId { get; set; }

        /// <summary>AES ciphertext of WhatsApp provider fields.</summary>
        public string? WhatsAppProviderConfigProtected { get; set; }

        /// <summary>When false, the automatic daily run skips this agency.</summary>
        public bool AutoSendEnabled { get; set; }

        /// <summary>UTC time the row was first saved.</summary>
        public DateTime? CreatedOn { get; set; }

        /// <summary>UTC time the row was last saved.</summary>
        public DateTime? UpdatedOn { get; set; }
    }
}
