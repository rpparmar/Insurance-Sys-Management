namespace InsuranceSys.Application.DTO;

/// <summary>
/// Rendered reminder text plus the provider template id and ordered variable values.
/// </summary>
public sealed class MessageTemplateRenderResult
{
    /// <summary>False when WhatsApp has no active template for the occasion.</summary>
    public bool Success { get; init; }

    /// <summary>Skip or failure reason when <see cref="Success"/> is false.</summary>
    public string ErrorMessage { get; init; } = string.Empty;

    /// <summary>Plain text after whitelist token replacement.</summary>
    public string RenderedText { get; init; } = string.Empty;

    /// <summary>DLT template id or WhatsApp template name. Empty for generic SMS fallback.</summary>
    public string ProviderTemplateId { get; init; } = string.Empty;

    /// <summary>Variable values in the order the provider expects.</summary>
    public IReadOnlyList<string> OrderedVariables { get; init; } = [];
}
