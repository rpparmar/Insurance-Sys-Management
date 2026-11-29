using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models;

/// <summary>
/// SMTP and sender fields displayed on the Settings page.
/// The password is posted only when the agency replaces the stored value.
/// </summary>
public sealed class EmailSettingsViewModel
{
    /// <summary>SMTP host. Blank is valid; a value is limited to 255 characters.</summary>
    [Display(Name = "SMTP Server")]
    [StringLength(255)]
    public string? SmtpHost { get; set; }

    [Display(Name = "SMTP Server Port")]
    [Range(1, 65535, ErrorMessage = "Enter a port between 1 and 65535")]
    public int? SmtpPort { get; set; }

    /// <summary>SMTP account name. Blank is valid.</summary>
    [Display(Name = "User Name")]
    [StringLength(256)]
    public string? UserName { get; set; }

    /// <summary>Posted SMTP password. Left blank to keep the stored password.</summary>
    [Display(Name = "App Password")]
    [DataType(DataType.Password)]
    [StringLength(40)]
    public string? Password { get; set; }

    [Display(Name = "Connection Timeout (in seconds)")]
    [Range(1, 300, ErrorMessage = "Enter a timeout between 1 and 300 seconds")]
    public int? ConnectionTimeoutSeconds { get; set; }

    /// <summary>Optional SMTP authentication domain. Blank is valid.</summary>
    [Display(Name = "Domain")]
    [StringLength(255)]
    public string? Domain { get; set; }

    [Display(Name = "Use SSL")]
    public bool UseSsl { get; set; }

    /// <summary>From address. Blank is valid; a value must be an email address.</summary>
    [Display(Name = "Send As Address")]
    [EmailAddress(ErrorMessage = "Enter a valid send-as email address")]
    [StringLength(256)]
    public string? SendAsAddress { get; set; }

    /// <summary>Optional reporting recipients. Blank is valid.</summary>
    [Display(Name = "Reporting Email Address")]
    [StringLength(500)]
    public string? ReportingEmailAddress { get; set; }
}
