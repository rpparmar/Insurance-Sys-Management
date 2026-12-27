namespace InsuranceSys.Application.DTO;

/// <summary>
/// WhatsApp settings for one agency. Secrets are never returned on a read.
/// </summary>
public sealed class AgencyWhatsAppSettingsDto
{
    /// <summary>When false, WhatsApp sends are refused.</summary>
    public bool WhatsAppEnabled { get; init; }

    /// <summary>Provider key. Limited to adapters that support WhatsApp.</summary>
    public string ProviderKey { get; init; } = string.Empty;

    /// <summary>Sender id or integrated number.</summary>
    public string SenderId { get; init; } = string.Empty;

    /// <summary>Posted provider fields. Blank secrets keep the stored value.</summary>
    public Dictionary<string, string> ProviderFields { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Secret field names that already have a stored value.</summary>
    public HashSet<string> SavedSecretFields { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
