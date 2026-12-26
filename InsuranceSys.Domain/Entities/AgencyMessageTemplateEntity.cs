namespace InsuranceSys.Domain.Entities;

/// <summary>
/// One approved SMS or WhatsApp template for an agency occasion.
/// </summary>
public class AgencyMessageTemplateEntity
{
    /// <summary>Identity key.</summary>
    public int AgencyMessageTemplateId { get; set; }

    /// <summary>Sms or WhatsApp.</summary>
    public string Channel { get; set; } = string.Empty;

    /// <summary>Due, Birthday, or Anniversary.</summary>
    public string Occasion { get; set; } = string.Empty;

    /// <summary>DLT template id or WhatsApp template name.</summary>
    public string ProviderTemplateId { get; set; } = string.Empty;

    /// <summary>Approved text with whitelist tokens.</summary>
    public string BodyText { get; set; } = string.Empty;

    /// <summary>Comma-separated token names in provider order.</summary>
    public string VariableOrder { get; set; } = string.Empty;

    /// <summary>Optional comma-separated provider variable names in the same order as <see cref="VariableOrder"/>.</summary>
    public string? ProviderVariableNames { get; set; }

    /// <summary>When false, the row is ignored and another active row may exist for the same pair.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC time the row was first saved.</summary>
    public DateTime? CreatedOn { get; set; }

    /// <summary>UTC time the row was last saved.</summary>
    public DateTime? UpdatedOn { get; set; }
}
