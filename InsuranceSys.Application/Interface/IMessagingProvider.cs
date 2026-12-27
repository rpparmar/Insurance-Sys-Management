using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// One SMS or WhatsApp provider adapter. A new provider is one class plus one DI registration.
/// </summary>
public interface IMessagingProvider
{
    /// <summary>Stable lowercase key stored on the agency settings row.</summary>
    string ProviderKey { get; }

    /// <summary>Name shown in the settings dropdown.</summary>
    string DisplayName { get; }

    /// <summary>Channels this adapter can send. A subset of SMS and WhatsApp.</summary>
    IReadOnlySet<NotificationChannel> SupportedChannels { get; }

    /// <summary>Fields the settings page renders for this provider.</summary>
    IReadOnlyList<ProviderFieldDescriptor> ConfigFields { get; }

    /// <summary>
    /// Sends one message. Provider errors become a failed result and are not thrown.
    /// </summary>
    Task<ProviderSendResult> SendAsync(ProviderSendRequest request, CancellationToken cancellationToken);
}
