using InsuranceSys.Application.DTO;

namespace Insurancesys.web.Models;

/// <summary>
/// One provider choice and the fields the settings page renders for it.
/// </summary>
public sealed class ProviderOptionViewModel
{
    /// <summary>Stable provider key.</summary>
    public string ProviderKey { get; init; } = string.Empty;

    /// <summary>Name shown in the dropdown.</summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Fields rendered when this provider is selected.</summary>
    public IReadOnlyList<ProviderFieldDescriptor> ConfigFields { get; init; } = [];
}
