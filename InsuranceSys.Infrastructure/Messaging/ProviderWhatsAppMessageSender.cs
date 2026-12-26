using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Sends WhatsApp through the agency provider. A missing template is refused by the caller.
/// </summary>
public sealed class ProviderWhatsAppMessageSender : IWhatsAppMessageSender
{
    private readonly IMessagingProviderRegistry _registry;

    /// <summary>Creates the sender.</summary>
    public ProviderWhatsAppMessageSender(IMessagingProviderRegistry registry)
    {
        _registry = registry;
    }

    /// <inheritdoc />
    public async Task<MessageSendResult> SendAsync(
        AgencyCommunicationSettingsEntity settings,
        string toPhone,
        string plainTextBody,
        CancellationToken cancellationToken)
    {
        return await SendAsync(settings, toPhone, plainTextBody, string.Empty, [], cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Sends one WhatsApp template message with the rendered body and ordered variables.</summary>
    public async Task<MessageSendResult> SendAsync(
        AgencyCommunicationSettingsEntity settings,
        string toPhone,
        string plainTextBody,
        string providerTemplateId,
        IReadOnlyList<string> orderedVariables,
        CancellationToken cancellationToken)
    {
        if (settings == null || !settings.WhatsAppEnabled || string.IsNullOrWhiteSpace(settings.WhatsAppProviderKey))
            return MessageSendResult.Failed(Constants.CommunicationMessages.WhatsAppNotConfigured);

        var resolved = _registry.Resolve(settings.WhatsAppProviderKey, NotificationChannel.WhatsApp);
        if (!resolved.Success || resolved.Provider == null)
            return MessageSendResult.Failed(resolved.ErrorMessage);

        Dictionary<string, string> config;
        try
        {
            config = ProviderConfigProtector.BuildSendConfig(settings, NotificationChannel.WhatsApp);
        }
        catch (Exception ex) when (ProviderConfigProtector.IsDecryptFailure(ex))
        {
            return MessageSendResult.Failed(Constants.CommunicationMessages.WhatsAppSendFailed);
        }

        var result = await resolved.Provider.SendAsync(
            new ProviderSendRequest
            {
                Channel = NotificationChannel.WhatsApp,
                Recipient = toPhone,
                SenderId = settings.WhatsAppSenderId ?? string.Empty,
                TemplateKey = "whatsapp",
                ProviderTemplateId = providerTemplateId,
                RenderedText = plainTextBody,
                OrderedVariables = orderedVariables,
                ProviderConfig = config
            },
            cancellationToken).ConfigureAwait(false);

        if (result.Success)
            return MessageSendResult.Succeeded(settings.WhatsAppProviderKey, result.ProviderMessageId);

        var error = string.IsNullOrWhiteSpace(result.SafeErrorMessage)
            ? Constants.CommunicationMessages.WhatsAppSendFailed
            : result.SafeErrorMessage;
        return MessageSendResult.Failed(error, settings.WhatsAppProviderKey, result.IsRetryable);
    }
}
