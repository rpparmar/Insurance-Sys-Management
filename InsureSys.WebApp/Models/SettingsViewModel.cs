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

    /// <summary>SMS provider fields. Secrets stay blank.</summary>
    public SmsSettingsViewModel SmsSettings { get; set; } = new();

    /// <summary>WhatsApp provider fields. Secrets stay blank.</summary>
    public WhatsAppSettingsViewModel WhatsAppSettings { get; set; } = new();

    /// <summary>Agency message templates.</summary>
    public List<MessageTemplateViewModel> Templates { get; set; } = [];

    /// <summary>When true, the automatic daily run may send for this agency.</summary>
    public bool AutoSendEnabled { get; set; }

    /// <summary>SMS providers for the dropdown.</summary>
    public List<ProviderOptionViewModel> SmsProviders { get; set; } = [];

    /// <summary>WhatsApp providers for the dropdown.</summary>
    public List<ProviderOptionViewModel> WhatsAppProviders { get; set; } = [];

    /// <summary>
    /// Recipient used by the settings test email. It is not stored and is not required when saving SMTP settings.
    /// </summary>
    [Display(Name = "To Email Address")]
    [Required(ErrorMessage = "Enter a recipient email address")]
    [EmailAddress(ErrorMessage = "Enter a valid recipient email address")]
    [StringLength(256)]
    public string TestRecipientEmail { get; set; } = string.Empty;

    /// <summary>Recipient used by the settings test SMS. It is not stored.</summary>
    [Display(Name = "To Phone Number")]
    [StringLength(32)]
    public string TestRecipientPhone { get; set; } = string.Empty;

    /// <summary>Occasion whose template is used for a non-generic SMS or WhatsApp test.</summary>
    public string TestOccasion { get; set; } = "Due";
}
