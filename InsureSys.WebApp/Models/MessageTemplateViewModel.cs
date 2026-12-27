using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models;

/// <summary>
/// One message template posted from the Settings page.
/// </summary>
public sealed class MessageTemplateViewModel
{
    /// <summary>Identity. Zero for a new row.</summary>
    public int AgencyMessageTemplateId { get; set; }

    /// <summary>Sms or WhatsApp.</summary>
    [Required]
    [StringLength(16)]
    public string Channel { get; set; } = "Sms";

    /// <summary>Due, Birthday, or Anniversary.</summary>
    [Required]
    [StringLength(32)]
    public string Occasion { get; set; } = "Due";

    /// <summary>DLT template id or WhatsApp template name.</summary>
    [Required]
    [StringLength(100)]
    public string ProviderTemplateId { get; set; } = string.Empty;

    /// <summary>Approved text with whitelist tokens.</summary>
    [Required]
    [StringLength(1000)]
    public string BodyText { get; set; } = string.Empty;

    /// <summary>Comma-separated token names in provider order.</summary>
    [Required]
    [StringLength(200)]
    public string VariableOrder { get; set; } = string.Empty;

    /// <summary>Optional provider variable names in the same order as VariableOrder.</summary>
    [StringLength(200)]
    public string? ProviderVariableNames { get; set; }

    /// <summary>When false, the row is not used for sending.</summary>
    public bool IsActive { get; set; } = true;
}
