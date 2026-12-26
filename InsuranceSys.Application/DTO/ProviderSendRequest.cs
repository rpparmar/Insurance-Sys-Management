using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.DTO;

/// <summary>
/// One outbound SMS or WhatsApp call. Decrypted provider values live only for this call.
/// </summary>
public sealed class ProviderSendRequest
{
    /// <summary>SMS or WhatsApp.</summary>
    public NotificationChannel Channel { get; init; }

    /// <summary>Recipient digits. Adapters format the number as their provider requires.</summary>
    public string Recipient { get; init; } = string.Empty;

    /// <summary>Sender id or WhatsApp integrated number.</summary>
    public string SenderId { get; init; } = string.Empty;

    /// <summary>Occasion or settings-test key used only for logging context.</summary>
    public string TemplateKey { get; init; } = string.Empty;

    /// <summary>DLT template id or WhatsApp template name. Empty for the generic gateway.</summary>
    public string ProviderTemplateId { get; init; } = string.Empty;

    /// <summary>Rendered plain text. The generic gateway posts this body.</summary>
    public string RenderedText { get; init; } = string.Empty;

    /// <summary>Template variable values in the order the provider expects.</summary>
    public IReadOnlyList<string> OrderedVariables { get; init; } = [];

    /// <summary>Decrypted provider fields for this call only.</summary>
    public IReadOnlyDictionary<string, string> ProviderConfig { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Agency id used only in safe log lines. Zero when unknown.</summary>
    public int AgencyId { get; init; }
}
