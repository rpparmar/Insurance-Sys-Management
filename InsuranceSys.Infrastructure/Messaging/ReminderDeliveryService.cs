using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Plans, sends, and logs one reminder on email, SMS, and WhatsApp.
/// Callers supply the tenant context so the scheduler does not need HttpContext.
/// </summary>
public sealed class ReminderDeliveryService
{
    private const int FailureReasonMaxLength = 200;
    private const string EmailCouldNotBeSent = "Email could not be sent.";
    private const string SmsCouldNotBeSent = "SMS could not be sent.";
    private const string WhatsAppCouldNotBeSent = "WhatsApp could not be sent.";

    private readonly IEmailSender _emailSender;
    private readonly ITextMessageSender _textMessageSender;
    private readonly IWhatsAppMessageSender _whatsAppMessageSender;
    private readonly IMessagingProviderRegistry _registry;
    private readonly IMessageTemplateRenderer _templateRenderer;
    private readonly ILogger<ReminderDeliveryService> _logger;

    /// <summary>Creates the delivery service.</summary>
    public ReminderDeliveryService(
        IEmailSender emailSender,
        ITextMessageSender textMessageSender,
        IWhatsAppMessageSender whatsAppMessageSender,
        IMessagingProviderRegistry registry,
        IMessageTemplateRenderer templateRenderer,
        ILogger<ReminderDeliveryService> logger)
    {
        _emailSender = emailSender;
        _textMessageSender = textMessageSender;
        _whatsAppMessageSender = whatsAppMessageSender;
        _registry = registry;
        _templateRenderer = templateRenderer;
        _logger = logger;
    }

    /// <summary>Qualifies the reminder and sends every enabled channel.</summary>
    public async Task<ReminderSendOutcome> SendAsync(
        EfdbContext context,
        int customerId,
        NotificationOccasion occasion,
        int? policyId,
        DateOnly today,
        bool automaticRetry,
        int maxAttempts,
        CancellationToken cancellationToken)
    {
        var qualified = await QualifyAsync(context, customerId, occasion, policyId, today, cancellationToken)
            .ConfigureAwait(false);
        if (qualified.Error != null || qualified.Reminder == null)
            return Blocked(qualified.Error ?? "This reminder cannot be sent.");

        var reminder = qualified.Reminder;
        var renewal = occasion == NotificationOccasion.Due;
        var emailPlan = PlanEmail(reminder.Customer, reminder.Policy, renewal);
        var smsPlan = PlanSms(reminder.Customer, reminder.Policy, renewal);
        var whatsAppPlan = PlanWhatsApp(reminder.Customer, reminder.Policy, renewal);
        var subject = SubjectFor(occasion);
        var settings = await context.EFAgencyCommunicationSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        var emailAttempt = await DeliverSafeAsync(
            context, settings, reminder, NotificationChannel.Email, "email", emailPlan, subject,
            automaticRetry, maxAttempts, cancellationToken).ConfigureAwait(false);
        var smsAttempt = await DeliverSafeAsync(
            context, settings, reminder, NotificationChannel.Sms, "SMS", smsPlan, subject,
            automaticRetry, maxAttempts, cancellationToken).ConfigureAwait(false);

        ReminderChannelAttempt? whatsAppAttempt = null;
        if (reminder.Customer.WhatsAppReminderEnabled)
        {
            whatsAppAttempt = await DeliverSafeAsync(
                context, settings, reminder, NotificationChannel.WhatsApp, "WhatsApp", whatsAppPlan, subject,
                automaticRetry, maxAttempts, cancellationToken).ConfigureAwait(false);
        }

        return ReminderSendOutcomeComposer.Compose(emailAttempt, smsAttempt, whatsAppAttempt);
    }

    /// <summary>Loads the customer and policy and checks the review window.</summary>
    public async Task<(QualifiedReminder? Reminder, string? Error)> QualifyAsync(
        EfdbContext context,
        int customerId,
        NotificationOccasion occasion,
        int? policyId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var customer = await context.EFCustomers.AsNoTracking()
            .FirstOrDefaultAsync(item => item.CustomerID == customerId && item.IsActive && !item.IsDeleted, cancellationToken)
            .ConfigureAwait(false);
        if (customer == null)
            return (null, "Customer not found.");

        if (occasion == NotificationOccasion.Due)
        {
            var policy = await context.EFPolicyDetails.AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.PolicyId == policyId && item.CustomerID == customerId && item.IsActive && !item.IsDeleted,
                    cancellationToken)
                .ConfigureAwait(false);
            if (policy == null)
                return (null, "Policy not found.");

            var dueDate = KolkataReminderCalendar.ToDateOnly(policy.PolicyDueDate);
            if (dueDate == null || !KolkataReminderCalendar.IsOnOrWithin(dueDate.Value, today, KolkataReminderCalendar.DueWindowDays))
                return (null, "This reminder is no longer on the review list.");

            return (new QualifiedReminder(customer, policy, dueDate.Value, occasion), null);
        }

        var source = occasion == NotificationOccasion.Birthday ? customer.DOB : customer.AnniversaryDate;
        var monthAndDay = KolkataReminderCalendar.ToDateOnly(source);
        if (monthAndDay == null
            || !KolkataReminderCalendar.TryGetUpcomingOccurrence(monthAndDay.Value, today, KolkataReminderCalendar.OccasionWindowDays, out var occurrence))
        {
            return (null, "This reminder is no longer on the review list.");
        }

        return (new QualifiedReminder(customer, null, occurrence, occasion), null);
    }

    private async Task<ReminderChannelAttempt> DeliverSafeAsync(
        EfdbContext context,
        AgencyCommunicationSettingsEntity? settings,
        QualifiedReminder reminder,
        NotificationChannel channel,
        string label,
        ChannelPlan plan,
        string subject,
        bool automaticRetry,
        int maxAttempts,
        CancellationToken cancellationToken)
    {
        try
        {
            return await DeliverChannelAsync(
                context, settings, reminder, channel, label, plan, subject, automaticRetry, maxAttempts, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(
                "Reminder delivery failed for customer {CustomerId} on {Channel}. {ExceptionType}",
                reminder.Customer.CustomerID,
                channel,
                ex.GetType().Name);
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.Failed, null);
        }
    }

    private async Task<ReminderChannelAttempt> DeliverChannelAsync(
        EfdbContext context,
        AgencyCommunicationSettingsEntity? settings,
        QualifiedReminder reminder,
        NotificationChannel channel,
        string label,
        ChannelPlan plan,
        string subject,
        bool automaticRetry,
        int maxAttempts,
        CancellationToken cancellationToken)
    {
        var policyKey = reminder.Occasion == NotificationOccasion.Due ? reminder.Policy?.PolicyId ?? 0 : 0;
        var existing = await context.EFCustomerNotificationLogs
            .FirstOrDefaultAsync(
                row => row.CustomerId == reminder.Customer.CustomerID
                    && row.PolicyId == policyKey
                    && row.Channel == channel
                    && row.Occasion == reminder.Occasion
                    && row.OccasionDate == reminder.OccasionDate,
                cancellationToken)
            .ConfigureAwait(false);

        if (existing is { Status: NotificationDeliveryStatus.Sent })
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.AlreadySent, null);

        if (automaticRetry && existing != null)
        {
            if (existing.Status == NotificationDeliveryStatus.Skipped)
                return new ReminderChannelAttempt(label, ReminderChannelDisposition.Skipped, existing.FailureReason);
            if (existing.Status == NotificationDeliveryStatus.Failed
                && (!existing.IsRetryable || existing.AttemptCount >= maxAttempts))
            {
                return new ReminderChannelAttempt(label, ReminderChannelDisposition.Failed, null);
            }
        }

        if (!plan.Allowed)
        {
            await SaveLogAsync(
                context, existing, reminder, policyKey, channel, NotificationDeliveryStatus.Skipped,
                plan.BlockReason, null, null, existing?.AttemptCount ?? 1, false, cancellationToken)
                .ConfigureAwait(false);
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.Skipped, plan.BlockReason);
        }

        var rendered = await RenderAsync(context, reminder, channel, cancellationToken).ConfigureAwait(false);
        if (!rendered.Success)
        {
            await SaveLogAsync(
                context, existing, reminder, policyKey, channel, NotificationDeliveryStatus.Skipped,
                rendered.ErrorMessage, null, null, existing?.AttemptCount ?? 1, false, cancellationToken)
                .ConfigureAwait(false);
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.Skipped, rendered.ErrorMessage);
        }

        if (settings == null)
        {
            var missingReason = channel == NotificationChannel.Email
                ? Constants.CommunicationMessages.EmailNotConfigured
                : channel == NotificationChannel.WhatsApp
                    ? Constants.CommunicationMessages.WhatsAppNotConfigured
                    : Constants.CommunicationMessages.SmsNotConfigured;
            await SaveLogAsync(
                context, existing, reminder, policyKey, channel, NotificationDeliveryStatus.Failed,
                missingReason, null, null, NextAttempt(existing), false, cancellationToken)
                .ConfigureAwait(false);
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.Failed, null);
        }

        MessageSendResult delivery;
        if (channel == NotificationChannel.Email)
        {
            delivery = await _emailSender.SendAsync(settings, plan.Address!, subject, rendered.RenderedText, cancellationToken)
                .ConfigureAwait(false);
        }
        else if (channel == NotificationChannel.WhatsApp)
        {
            delivery = await _whatsAppMessageSender.SendAsync(
                settings, plan.Address!, rendered.RenderedText, rendered.ProviderTemplateId, rendered.OrderedVariables, cancellationToken)
                .ConfigureAwait(false);
        }
        else if (NeedsProviderTemplate(settings))
        {
            delivery = await SendTemplatedSmsAsync(settings, plan.Address!, rendered, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            delivery = await _textMessageSender.SendAsync(settings, plan.Address!, rendered.RenderedText, cancellationToken)
                .ConfigureAwait(false);
        }

        var status = delivery.Success ? NotificationDeliveryStatus.Sent : NotificationDeliveryStatus.Failed;
        await SaveLogAsync(
            context,
            existing,
            reminder,
            policyKey,
            channel,
            status,
            delivery.Success ? null : ReminderFailureReason(channel, delivery.ErrorMessage),
            delivery.ProviderKey,
            delivery.ProviderMessageId,
            NextAttempt(existing),
            !delivery.Success && delivery.IsRetryable,
            cancellationToken).ConfigureAwait(false);

        return delivery.Success
            ? new ReminderChannelAttempt(label, ReminderChannelDisposition.Sent, null)
            : new ReminderChannelAttempt(label, ReminderChannelDisposition.Failed, null);
    }

    private async Task<MessageSendResult> SendTemplatedSmsAsync(
        AgencyCommunicationSettingsEntity settings,
        string toPhone,
        MessageTemplateRenderResult rendered,
        CancellationToken cancellationToken)
    {
        if (!settings.SmsEnabled)
            return MessageSendResult.Failed(Constants.CommunicationMessages.SmsNotConfigured);

        if (string.IsNullOrWhiteSpace(rendered.ProviderTemplateId))
            return MessageSendResult.Failed(Constants.CommunicationMessages.ProviderTemplateRequired, settings.SmsProviderKey, false);

        var resolved = _registry.Resolve(settings.SmsProviderKey, NotificationChannel.Sms);
        if (!resolved.Success || resolved.Provider == null)
            return MessageSendResult.Failed(resolved.ErrorMessage, settings.SmsProviderKey, false);

        Dictionary<string, string> config;
        try
        {
            config = ProviderConfigProtector.BuildSendConfig(settings, NotificationChannel.Sms);
        }
        catch (Exception ex) when (ProviderConfigProtector.IsDecryptFailure(ex))
        {
            return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed, settings.SmsProviderKey, false);
        }

        var result = await resolved.Provider.SendAsync(
            new ProviderSendRequest
            {
                Channel = NotificationChannel.Sms,
                Recipient = toPhone,
                SenderId = settings.SmsSenderId ?? string.Empty,
                TemplateKey = "sms",
                ProviderTemplateId = rendered.ProviderTemplateId,
                RenderedText = rendered.RenderedText,
                OrderedVariables = rendered.OrderedVariables,
                ProviderConfig = config
            },
            cancellationToken).ConfigureAwait(false);

        return result.Success
            ? MessageSendResult.Succeeded(settings.SmsProviderKey, result.ProviderMessageId)
            : MessageSendResult.Failed(
                string.IsNullOrWhiteSpace(result.SafeErrorMessage) ? Constants.CommunicationMessages.SmsSendFailed : result.SafeErrorMessage,
                settings.SmsProviderKey,
                result.IsRetryable);
    }

    private async Task<MessageTemplateRenderResult> RenderAsync(
        EfdbContext context,
        QualifiedReminder reminder,
        NotificationChannel channel,
        CancellationToken cancellationToken)
    {
        if (channel == NotificationChannel.Email)
        {
            var firstName = DisplayFirstName(reminder.Customer.FirstName);
            var body = reminder.Occasion switch
            {
                NotificationOccasion.Due => CustomerReminderTemplates.RenewalBody(
                    firstName,
                    DisplayPolicyNumber(reminder.Policy?.PolicyNumber),
                    reminder.OccasionDate),
                NotificationOccasion.Birthday => CustomerReminderTemplates.BirthdayBody(firstName),
                _ => CustomerReminderTemplates.AnniversaryBody(firstName)
            };
            return new MessageTemplateRenderResult { Success = true, RenderedText = body };
        }

        AgencyMessageTemplateEntity? template = null;
        if (context.EFAgencyMessageTemplates != null)
        {
            var channelName = channel.ToString();
            var occasionName = reminder.Occasion.ToString();
            template = await context.EFAgencyMessageTemplates.AsNoTracking()
                .FirstOrDefaultAsync(
                    row => row.IsActive && row.Channel == channelName && row.Occasion == occasionName,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return _templateRenderer.Render(
            template,
            channel,
            reminder.Occasion,
            new MessageTemplateData
            {
                FirstName = DisplayFirstName(reminder.Customer.FirstName),
                PolicyNumber = DisplayPolicyNumber(reminder.Policy?.PolicyNumber),
                DueDate = reminder.OccasionDate
            });
    }

    private static bool NeedsProviderTemplate(AgencyCommunicationSettingsEntity settings)
        => !string.IsNullOrWhiteSpace(settings.SmsProviderKey)
            && !string.Equals(settings.SmsProviderKey, Constants.CommunicationSettings.GenericProviderKey, StringComparison.OrdinalIgnoreCase);

    private static int NextAttempt(CustomerNotificationLogEntity? existing)
        => existing == null ? 1 : existing.AttemptCount + 1;

    private static string ReminderFailureReason(NotificationChannel channel, string errorMessage)
    {
        if (channel == NotificationChannel.Email)
        {
            return errorMessage == Constants.CommunicationMessages.EmailNotConfigured
                ? Constants.CommunicationMessages.EmailNotConfigured
                : EmailCouldNotBeSent;
        }

        if (channel == NotificationChannel.WhatsApp)
        {
            return errorMessage == Constants.CommunicationMessages.WhatsAppNotConfigured
                || errorMessage == Constants.CommunicationMessages.WhatsAppTemplateMissing
                ? errorMessage
                : WhatsAppCouldNotBeSent;
        }

        return errorMessage == Constants.CommunicationMessages.SmsNotConfigured
            ? Constants.CommunicationMessages.SmsNotConfigured
            : SmsCouldNotBeSent;
    }

    private async Task SaveLogAsync(
        EfdbContext context,
        CustomerNotificationLogEntity? existing,
        QualifiedReminder reminder,
        int policyKey,
        NotificationChannel channel,
        NotificationDeliveryStatus status,
        string? reason,
        string? providerKey,
        string? providerMessageId,
        int attemptCount,
        bool isRetryable,
        CancellationToken cancellationToken)
    {
        var row = existing ?? new CustomerNotificationLogEntity
        {
            CustomerId = reminder.Customer.CustomerID,
            Channel = channel,
            Occasion = reminder.Occasion,
            OccasionDate = reminder.OccasionDate
        };

        row.PolicyId = policyKey;
        row.Status = status;
        row.SentOnUtc = DateTime.UtcNow;
        row.FailureReason = TrimReason(reason);
        row.ProviderKey = providerKey;
        row.ProviderMessageId = providerMessageId;
        row.AttemptCount = attemptCount;
        row.IsRetryable = isRetryable;

        if (existing == null)
            context.EFCustomerNotificationLogs.Add(row);

        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            context.Entry(row).State = EntityState.Detached;
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is SqlException sql && sql.Number is 2601 or 2627;

    private static ChannelPlan PlanEmail(CustomerEntity customer, PolicyDetailsEntity? policy, bool renewal)
    {
        var reasons = new List<string>();
        if (!customer.EmailReminderEnabled)
            reasons.Add("Email reminder is turned off for this customer");
        if (renewal && policy is { RenewalEmailEnabled: false })
            reasons.Add("Renewal email is turned off for this policy");
        if (!ReminderAddressRules.IsValidEmail(customer.Email))
            reasons.Add("the customer has no valid email address");

        return reasons.Count == 0
            ? ChannelPlan.Allow(customer.Email!.Trim())
            : ChannelPlan.Skip(JoinReasons(reasons));
    }

    private static ChannelPlan PlanSms(CustomerEntity customer, PolicyDetailsEntity? policy, bool renewal)
    {
        var reasons = new List<string>();
        if (!customer.SmsReminderEnabled)
            reasons.Add("SMS reminder is turned off for this customer");
        if (renewal && policy is { RenewalSmsEnabled: false })
            reasons.Add("Renewal SMS is turned off for this policy");

        var phone = ReminderAddressRules.NormalizeTenDigitPhone(customer.Phone);
        if (phone == null)
            reasons.Add("the customer has no 10-digit phone number");

        return reasons.Count == 0
            ? ChannelPlan.Allow(phone!)
            : ChannelPlan.Skip(JoinReasons(reasons));
    }

    /// <summary>WhatsApp requires the customer opt-in, the policy switch for due reminders, and a 10-digit number.</summary>
    public static ChannelPlan PlanWhatsApp(CustomerEntity customer, PolicyDetailsEntity? policy, bool renewal)
    {
        var reasons = new List<string>();
        if (!customer.WhatsAppReminderEnabled)
            reasons.Add("WhatsApp reminder is turned off for this customer");
        if (renewal && policy is { RenewalWhatsAppEnabled: false })
            reasons.Add("Renewal WhatsApp is turned off for this policy");

        var phone = ReminderAddressRules.NormalizeTenDigitPhone(customer.Phone);
        if (phone == null)
            reasons.Add("the customer has no 10-digit phone number");

        return reasons.Count == 0
            ? ChannelPlan.Allow(phone!)
            : ChannelPlan.Skip(JoinReasons(reasons));
    }

    private static string SubjectFor(NotificationOccasion occasion)
        => occasion switch
        {
            NotificationOccasion.Due => CustomerReminderTemplates.RenewalSubject,
            NotificationOccasion.Birthday => CustomerReminderTemplates.BirthdaySubject,
            _ => CustomerReminderTemplates.AnniversarySubject
        };

    private static string DisplayFirstName(string? firstName)
    {
        var clean = MessageTemplateRenderer.OneLine(firstName);
        return clean.Length == 0 ? "Customer" : clean;
    }

    private static string DisplayPolicyNumber(string? policyNumber)
    {
        var clean = MessageTemplateRenderer.OneLine(policyNumber);
        return clean.Length == 0 ? "on file" : clean;
    }

    private static string JoinReasons(List<string> reasons)
    {
        var cleaned = reasons.Select(reason => reason.Trim().TrimEnd('.')).ToList();
        var text = cleaned.Count == 1 ? cleaned[0] : string.Join(", and ", cleaned);
        return text + ".";
    }

    private static string? TrimReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return null;

        var trimmed = reason.Trim();
        return trimmed.Length <= FailureReasonMaxLength ? trimmed : trimmed[..FailureReasonMaxLength];
    }

    private static ReminderSendOutcome Blocked(string message)
        => new() { Message = message };

    /// <summary>Customer and policy loaded for one send.</summary>
    public sealed record QualifiedReminder(
        CustomerEntity Customer,
        PolicyDetailsEntity? Policy,
        DateOnly OccasionDate,
        NotificationOccasion Occasion);

    /// <summary>Whether a channel may send, with the address or the skip reason.</summary>
    public readonly record struct ChannelPlan(bool Allowed, string? Address, string? BlockReason)
    {
        /// <summary>The channel may send to this address.</summary>
        public static ChannelPlan Allow(string address) => new(true, address, null);

        /// <summary>The channel is skipped for this reason.</summary>
        public static ChannelPlan Skip(string reason) => new(false, null, reason);
    }
}
