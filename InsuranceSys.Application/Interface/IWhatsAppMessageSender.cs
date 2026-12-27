using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Sends one WhatsApp message through the agency provider.
/// </summary>
public interface IWhatsAppMessageSender
{
    /// <summary>
    /// Sends one WhatsApp message. Returns a failed result without calling HTTP when WhatsApp is disabled.
    /// Decrypts stored credentials only for that call.
    /// </summary>
    Task<MessageSendResult> SendAsync(
        AgencyCommunicationSettingsEntity settings,
        string toPhone,
        string plainTextBody,
        CancellationToken cancellationToken);

    /// <summary>
    /// Sends one WhatsApp template message with the approved template name and ordered variables.
    /// </summary>
    Task<MessageSendResult> SendAsync(
        AgencyCommunicationSettingsEntity settings,
        string toPhone,
        string plainTextBody,
        string providerTemplateId,
        IReadOnlyList<string> orderedVariables,
        CancellationToken cancellationToken);
}
