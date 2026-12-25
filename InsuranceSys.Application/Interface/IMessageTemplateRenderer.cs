using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Renders one agency template, or the built-in SMS copy when no active SMS template exists.
/// </summary>
public interface IMessageTemplateRenderer
{
    /// <summary>
    /// Replaces whitelist tokens only. WhatsApp fails when <paramref name="template"/> is missing.
    /// SMS falls back to <c>CustomerReminderTemplates</c> with an empty provider template id.
    /// </summary>
    MessageTemplateRenderResult Render(
        AgencyMessageTemplateEntity? template,
        NotificationChannel channel,
        NotificationOccasion occasion,
        MessageTemplateData data);

    /// <summary>
    /// Returns null when the body and variable order are valid. Otherwise a safe validation message.
    /// </summary>
    string? ValidateTemplate(string bodyText, string variableOrder);
}
