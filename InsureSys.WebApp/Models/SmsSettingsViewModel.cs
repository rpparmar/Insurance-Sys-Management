using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models;

/// <summary>
/// SMS gateway fields displayed on the Settings page. The API key is never loaded from storage.
/// </summary>
public sealed class SmsSettingsViewModel
{
    /// <summary>Turns the agency SMS gateway on or off.</summary>
    [Display(Name = "Enable SMS")]
    public bool SmsEnabled { get; set; }

    /// <summary>Selected provider key.</summary>
    [Display(Name = "SMS Provider")]
    [StringLength(32)]
    public string ProviderKey { get; set; } = "generic";

    /// <summary>HTTPS address of the agency SMS gateway.</summary>
    [Display(Name = "SMS Gateway URL")]
    [StringLength(500)]
    public string SmsGatewayUrl { get; set; } = string.Empty;

    /// <summary>Sender id presented to the SMS gateway.</summary>
    [Display(Name = "Sender Id")]
    [StringLength(64)]
    public string SmsSenderId { get; set; } = string.Empty;

    /// <summary>Posted API key. Left blank to keep the stored key.</summary>
    [Display(Name = "API Key")]
    [DataType(DataType.Password)]
    [StringLength(512)]
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>True when a generic API key is already stored.</summary>
    public bool HasSavedApiKey { get; set; }

    /// <summary>Posted provider fields keyed by descriptor name.</summary>
    public Dictionary<string, string> ProviderFields { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Secret field names that already have a stored value.</summary>
    public HashSet<string> SavedSecretFields { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
