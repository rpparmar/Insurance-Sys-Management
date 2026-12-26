using InsuranceSys.Application.Interface;

namespace InsuranceSys.Application.DTO;

/// <summary>
/// Result of looking up a provider for one channel.
/// </summary>
public sealed class ProviderResolveResult
{
    /// <summary>The matching provider when the key and channel are supported.</summary>
    public IMessagingProvider? Provider { get; init; }

    /// <summary>Safe failure text when <see cref="Provider"/> is null.</summary>
    public string ErrorMessage { get; init; } = string.Empty;

    /// <summary>True when a provider was found.</summary>
    public bool Success => Provider != null;
}
