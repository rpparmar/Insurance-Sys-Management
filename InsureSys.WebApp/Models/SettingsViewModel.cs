using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models;

/// <summary>
/// Root view model for the Settings page. It carries the agency email gateway fields.
/// </summary>
public sealed class SettingsViewModel
{
    /// <summary>
    /// SMTP configuration bound to the Email Settings section.
    /// </summary>
    public EmailSettingsViewModel EmailSettings { get; set; } = new();

    /// <summary>
    /// Recipient used by the settings test email. It is not stored and is not required when saving SMTP settings.
    /// </summary>
    [Display(Name = "To Email Address")]
    [Required(ErrorMessage = "Enter a recipient email address")]
    [EmailAddress(ErrorMessage = "Enter a valid recipient email address")]
    [StringLength(256)]
    public string TestRecipientEmail { get; set; } = string.Empty;
}
