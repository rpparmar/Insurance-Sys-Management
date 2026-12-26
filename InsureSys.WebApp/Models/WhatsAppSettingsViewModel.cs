using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models;

/// <summary>
/// WhatsApp fields displayed on the Settings page. Secrets are never loaded from storage.
/// </summary>
public sealed class WhatsAppSettingsViewModel
{
    /// <summary>Turns WhatsApp sending on or off.</summary>
    [Display(Name = "Enable WhatsApp")]
    public bool WhatsAppEnabled { get; set; }

    /// <summary>Selected WhatsApp provider key.</summary>
    [Display(Name = "WhatsApp Provider")]
    [StringLength(32)]
    public string ProviderKey { get; set; } = string.Empty;

    /// <summary>Sender id or integrated number.</summary>
    [Display(Name = "Sender Id")]
    [StringLength(64)]
    public string SenderId { get; set; } = string.Empty;

    /// <summary>Posted provider fields keyed by descriptor name.</summary>
    public Dictionary<string, string> ProviderFields { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Secret field names that already have a stored value.</summary>
    public HashSet<string> SavedSecretFields { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
