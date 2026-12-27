namespace InsuranceSys.Application.DTO;

/// <summary>
/// One agency message template shown on the settings page.
/// </summary>
public sealed class AgencyMessageTemplateDto
{
    /// <summary>Identity. Zero for a new row.</summary>
    public int AgencyMessageTemplateId { get; init; }

    /// <summary>Sms or WhatsApp.</summary>
    public string Channel { get; init; } = string.Empty;

    /// <summary>Due, Birthday, or Anniversary.</summary>
    public string Occasion { get; init; } = string.Empty;

    /// <summary>DLT template id or WhatsApp template name.</summary>
    public string ProviderTemplateId { get; init; } = string.Empty;

    /// <summary>Approved text with whitelist tokens.</summary>
    public string BodyText { get; init; } = string.Empty;

    /// <summary>Comma-separated token names in provider order.</summary>
    public string VariableOrder { get; init; } = string.Empty;

    /// <summary>Optional provider variable names in the same order as <see cref="VariableOrder"/>.</summary>
    public string? ProviderVariableNames { get; init; }

    /// <summary>When false, the row is not used for sending.</summary>
    public bool IsActive { get; init; } = true;
}
