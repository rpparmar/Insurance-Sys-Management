using System.Globalization;
using System.Text.RegularExpressions;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using DomainConstants = InsuranceSys.Domain.Constants;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application;

/// <summary>
/// Replaces the whitelist tokens {{FirstName}}, {{PolicyNumber}}, and {{DueDate}}.
/// </summary>
public sealed class MessageTemplateRenderer : IMessageTemplateRenderer
{
    private static readonly HashSet<string> AllowedTokens = new(StringComparer.Ordinal)
    {
        "FirstName",
        "PolicyNumber",
        "DueDate"
    };

    private static readonly Regex TokenPattern = new(@"\{\{([A-Za-z]+)\}\}", RegexOptions.Compiled);

    /// <inheritdoc />
    public MessageTemplateRenderResult Render(
        AgencyMessageTemplateEntity? template,
        NotificationChannel channel,
        NotificationOccasion occasion,
        MessageTemplateData data)
    {
        if (template == null || !template.IsActive)
        {
            if (channel == NotificationChannel.WhatsApp)
            {
                return new MessageTemplateRenderResult
                {
                    Success = false,
                    ErrorMessage = DomainConstants.CommunicationMessages.WhatsAppTemplateMissing
                };
            }

            return new MessageTemplateRenderResult
            {
                Success = true,
                RenderedText = FallbackSms(occasion, data),
                ProviderTemplateId = string.Empty,
                OrderedVariables = []
            };
        }

        var values = BuildValues(data);
        var rendered = TokenPattern.Replace(template.BodyText, match =>
        {
            var token = match.Groups[1].Value;
            return values.TryGetValue(token, out var value) ? value : match.Value;
        });

        return new MessageTemplateRenderResult
        {
            Success = true,
            RenderedText = rendered,
            ProviderTemplateId = template.ProviderTemplateId,
            OrderedVariables = SplitOrder(template.VariableOrder)
                .Select(token => values.TryGetValue(token, out var value) ? value : string.Empty)
                .ToList()
        };
    }

    /// <inheritdoc />
    public string? ValidateTemplate(string bodyText, string variableOrder)
    {
        var used = TokenPattern.Matches(bodyText ?? string.Empty)
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (used.Any(token => !AllowedTokens.Contains(token)))
            return DomainConstants.CommunicationMessages.TemplateTokenNotAllowed;

        var ordered = SplitOrder(variableOrder);
        if (ordered.Count != used.Count
            || ordered.Any(token => !AllowedTokens.Contains(token))
            || used.Any(token => !ordered.Contains(token, StringComparer.Ordinal)))
        {
            return DomainConstants.CommunicationMessages.TemplateVariableOrderMismatch;
        }

        return null;
    }

    private static Dictionary<string, string> BuildValues(MessageTemplateData data)
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["FirstName"] = OneLine(data.FirstName),
            ["PolicyNumber"] = OneLine(data.PolicyNumber),
            ["DueDate"] = data.DueDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)
        };
    }

    private static string FallbackSms(NotificationOccasion occasion, MessageTemplateData data)
    {
        var firstName = OneLine(data.FirstName);
        if (firstName.Length == 0)
            firstName = "Customer";

        return occasion switch
        {
            NotificationOccasion.Due => CustomerReminderTemplates.RenewalBody(
                firstName,
                string.IsNullOrWhiteSpace(OneLine(data.PolicyNumber)) ? "on file" : OneLine(data.PolicyNumber),
                data.DueDate),
            NotificationOccasion.Birthday => CustomerReminderTemplates.BirthdayBody(firstName),
            _ => CustomerReminderTemplates.AnniversaryBody(firstName)
        };
    }

    private static List<string> SplitOrder(string? variableOrder)
    {
        if (string.IsNullOrWhiteSpace(variableOrder))
            return [];

        return variableOrder
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .ToList();
    }

    /// <summary>Same one-line rules as the dashboard reminder copy.</summary>
    public static string OneLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var parts = value.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var joined = string.Join(' ', parts);
        return joined.Length <= 100 ? joined : joined[..100];
    }
}
