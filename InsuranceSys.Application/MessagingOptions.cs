namespace InsuranceSys.Application;

/// <summary>
/// Non-secret messaging settings bound from the Messaging configuration section.
/// </summary>
public sealed class MessagingOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Messaging";

    /// <summary>Country code prepended when a provider needs an international number.</summary>
    public string DefaultCountryCode { get; set; } = "91";
}
