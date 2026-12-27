using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Looks up providers registered as <see cref="IMessagingProvider"/>.
/// </summary>
public sealed class MessagingProviderRegistry : IMessagingProviderRegistry
{
    private readonly IReadOnlyList<IMessagingProvider> _providers;

    /// <summary>Creates the registry from every registered adapter.</summary>
    public MessagingProviderRegistry(IEnumerable<IMessagingProvider> providers)
    {
        _providers = providers.ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<IMessagingProvider> Providers => _providers;

    /// <inheritdoc />
    public ProviderResolveResult Resolve(string? providerKey, NotificationChannel channel)
    {
        if (string.IsNullOrWhiteSpace(providerKey))
        {
            return new ProviderResolveResult
            {
                ErrorMessage = Constants.CommunicationMessages.UnknownProvider
            };
        }

        var provider = _providers.FirstOrDefault(item =>
            string.Equals(item.ProviderKey, providerKey.Trim(), StringComparison.OrdinalIgnoreCase));
        if (provider == null)
        {
            return new ProviderResolveResult
            {
                ErrorMessage = Constants.CommunicationMessages.UnknownProvider
            };
        }

        if (!provider.SupportedChannels.Contains(channel))
        {
            return new ProviderResolveResult
            {
                ErrorMessage = Constants.CommunicationMessages.ProviderChannelUnsupported
            };
        }

        return new ProviderResolveResult { Provider = provider };
    }
}
