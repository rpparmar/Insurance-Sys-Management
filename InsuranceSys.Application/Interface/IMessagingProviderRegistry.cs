using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Resolves a registered messaging provider by key and channel.
/// </summary>
public interface IMessagingProviderRegistry
{
    /// <summary>Every registered provider, used to build the settings dropdowns.</summary>
    IReadOnlyList<IMessagingProvider> Providers { get; }

    /// <summary>
    /// Returns the provider for <paramref name="providerKey"/> when it supports <paramref name="channel"/>.
    /// An unknown key or unsupported channel is a failed result, not an exception.
    /// </summary>
    ProviderResolveResult Resolve(string? providerKey, NotificationChannel channel);
}
