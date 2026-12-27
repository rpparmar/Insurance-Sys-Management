namespace InsuranceSys.Application.DTO;

/// <summary>
/// One settings field a messaging provider needs. The settings page is built from this list.
/// </summary>
public sealed class ProviderFieldDescriptor
{
    /// <summary>Stable field name posted by the settings form.</summary>
    public required string Name { get; init; }

    /// <summary>Label shown beside the input.</summary>
    public required string Label { get; init; }

    /// <summary>True when the value is a credential and must never be returned to the browser.</summary>
    public bool IsSecret { get; init; }

    /// <summary>True when a save is refused if the field is empty and no stored value exists.</summary>
    public bool IsRequired { get; init; }

    /// <summary>Short help text shown under the input.</summary>
    public string HelpText { get; init; } = string.Empty;
}
