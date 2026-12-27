using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Sends SMS through the agency provider. Generic agencies keep the previous gateway behaviour.
/// </summary>
public sealed class ProviderTextMessageSender : ITextMessageSender
{
    private readonly IMessagingProviderRegistry _registry;

    /// <summary>Creates the sender.</summary>
    public ProviderTextMessageSender(IMessagingProviderRegistry registry)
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
        if (settings == null || !settings.SmsEnabled)
            return MessageSendResult.Failed(Constants.CommunicationMessages.SmsNotConfigured);

        var providerKey = string.IsNullOrWhiteSpace(settings.SmsProviderKey)
            ? Constants.CommunicationSettings.GenericProviderKey
            : settings.SmsProviderKey;

        if (string.Equals(providerKey, Constants.CommunicationSettings.GenericProviderKey, StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(settings.SmsGatewayUrl))
        {
            return MessageSendResult.Failed(Constants.CommunicationMessages.SmsNotConfigured);
        }

        var resolved = _registry.Resolve(providerKey, NotificationChannel.Sms);
        if (!resolved.Success || resolved.Provider == null)
            return MessageSendResult.Failed(resolved.ErrorMessage);

        Dictionary<string, string> config;
        try
        {
            config = ProviderConfigProtector.BuildSendConfig(settings, NotificationChannel.Sms);
        }
        catch (Exception ex) when (ProviderConfigProtector.IsDecryptFailure(ex))
        {
            return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);
        }

        var result = await resolved.Provider.SendAsync(
            new ProviderSendRequest
            {
                Channel = NotificationChannel.Sms,
                Recipient = toPhone,
                SenderId = settings.SmsSenderId ?? string.Empty,
                TemplateKey = "settings",
                RenderedText = plainTextBody,
                ProviderConfig = config
            },
            cancellationToken).ConfigureAwait(false);

        if (result.Success)
            return MessageSendResult.Succeeded(providerKey, result.ProviderMessageId);

        var error = string.IsNullOrWhiteSpace(result.SafeErrorMessage)
            ? Constants.CommunicationMessages.SmsSendFailed
            : result.SafeErrorMessage;
        return MessageSendResult.Failed(error, providerKey, result.IsRetryable);
    }
}
