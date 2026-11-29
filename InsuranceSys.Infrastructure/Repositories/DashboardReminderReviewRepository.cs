using System.Globalization;
using System.Security.Cryptography;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using InsuranceSys.Infrastructure.Messaging;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>
/// Loads the dashboard review list from the signed-in agency and sends a reminder only when asked.
/// </summary>
public sealed class DashboardReminderReviewRepository : SharedEFdbContextRepositoryBase, IDashboardReminderReviewService
{
    private const int FailureReasonMaxLength = 200;
    private const string EmailCouldNotBeSent = "Email could not be sent.";
    private const string SmsCouldNotBeSent = "SMS could not be sent.";

    private readonly IEmailSender _emailSender;
    private readonly ITextMessageSender _textMessageSender;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<DashboardReminderReviewRepository> _logger;

    /// <summary>Creates the review repository for the current request's tenant.</summary>
    public DashboardReminderReviewRepository(
        IEFdbContextProvider contextProvider,
        IEmailSender emailSender,
        ITextMessageSender textMessageSender,
        IHttpContextAccessor httpContextAccessor,
        ILogger<DashboardReminderReviewRepository> logger)
        : base(contextProvider)
    {
        _emailSender = emailSender;
        _textMessageSender = textMessageSender;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DashboardReminderRow>> GetReviewListAsync(CancellationToken cancellationToken = default)
    {
        if (!HasTenantAgency())
            return [];

        var today = KolkataReminderCalendar.Today(DateTime.UtcNow);
        var context = await GetContextAsync();
        var dueRows = await LoadDuePoliciesAsync(context, today, cancellationToken);
        var occasionRows = await LoadOccasionsAsync(context, today, cancellationToken);

        var combined = new List<DraftRow>(dueRows.Count + occasionRows.Count);
        combined.AddRange(dueRows);
        combined.AddRange(occasionRows);
        combined.Sort(CompareRows);

        var rows = new List<DashboardReminderRow>(combined.Count);
        for (var index = 0; index < combined.Count; index++)
        {
            var draft = combined[index];
            rows.Add(new DashboardReminderRow
            {
                SerialNumber = index + 1,
                PolicyType = draft.PolicyType,
                FirstName = draft.FirstName,
                LastName = draft.LastName,
                InsurerName = draft.InsurerName,
                PolicyNumber = draft.PolicyNumber,
                PremiumDate = draft.PremiumDate,
                LastPremium = draft.LastPremium,
                Occasion = draft.Occasion,
                EncryptedCustomerId = Cryptography.EncryptUtf16UrlSafe(draft.CustomerId.ToString(CultureInfo.InvariantCulture)),
                PolicyId = draft.Occasion == NotificationOccasion.Due ? draft.PolicyId : null
            });
        }

        return rows;
    }

    /// <inheritdoc />
    public async Task<ReminderSendOutcome> SendAsync(ReminderSendCommand command, CancellationToken cancellationToken = default)
    {
        if (!HasTenantAgency())
            return Blocked("You cannot send reminders from this account.");

        if (!TryParseOccasion(command.Occasion, out var occasion))
            return Blocked("This reminder cannot be sent.");

        if (occasion == NotificationOccasion.Due && command.PolicyId is not > 0)
            return Blocked("This reminder cannot be sent.");

        if (!TryDecryptCustomerId(command.EncryptedCustomerId, out var customerId))
            return Blocked("Invalid customer reference.");

        var today = KolkataReminderCalendar.Today(DateTime.UtcNow);
        var context = await GetContextAsync();
        var qualified = await QualifyAsync(context, customerId, occasion, command.PolicyId, today, cancellationToken);
        if (qualified.Error != null || qualified.Reminder == null)
            return Blocked(qualified.Error ?? "This reminder cannot be sent.");

        var reminder = qualified.Reminder;
        var renewal = occasion == NotificationOccasion.Due;
        var emailPlan = PlanEmail(reminder.Customer, reminder.Policy, renewal);
        var smsPlan = PlanSms(reminder.Customer, reminder.Policy, renewal);
        var subject = SubjectFor(occasion);
        var body = BodyFor(reminder);
        var settings = await context.EFAgencyCommunicationSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var emailAttempt = await DeliverSafeAsync(
            context,
            settings,
            reminder,
            NotificationChannel.Email,
            "email",
            emailPlan,
            subject,
            body,
            cancellationToken);
        var smsAttempt = await DeliverSafeAsync(
            context,
            settings,
            reminder,
            NotificationChannel.Sms,
            "SMS",
            smsPlan,
            subject,
            body,
            cancellationToken);

        return ReminderSendOutcomeComposer.Compose(emailAttempt, smsAttempt);
    }

    /// <summary>AgencyAdmin and Agent carry an AgencyId claim. SuperAdmin does not open a tenant database.</summary>
    private bool HasTenantAgency()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        if (user.IsInRole(nameof(Roles.SuperAdmin)))
            return false;

        var claim = user.FindFirst("AgencyId")?.Value;
        return int.TryParse(claim, NumberStyles.None, CultureInfo.InvariantCulture, out var agencyId) && agencyId > 0;
    }

    private async Task<List<DraftRow>> LoadDuePoliciesAsync(EfdbContext context, DateOnly today, CancellationToken cancellationToken)
    {
        var rangeStart = today.AddDays(-1).ToDateTime(TimeOnly.MinValue);
        var rangeEnd = today.AddDays(KolkataReminderCalendar.DueWindowDays + 2).ToDateTime(TimeOnly.MinValue);

        var matches = await (
            from policy in context.EFPolicyDetails.AsNoTracking()
            join customer in context.EFCustomers.AsNoTracking() on policy.CustomerID equals customer.CustomerID
            where policy.IsActive
                && !policy.IsDeleted
                && customer.IsActive
                && !customer.IsDeleted
                && policy.PolicyDueDate != null
                && policy.PolicyDueDate >= rangeStart
                && policy.PolicyDueDate < rangeEnd
            select new
            {
                policy.PolicyId,
                policy.PolicyNumber,
                policy.PolicyDueDate,
                policy.GrosssPremium,
                policy.Company,
                policy.InsuranceTypeID,
                policy.CustomerID,
                customer.FirstName,
                customer.LastName
            }).ToListAsync(cancellationToken);

        var typeIds = matches.Select(match => match.InsuranceTypeID).Distinct().ToList();
        var policyTypes = typeIds.Count == 0
            ? new Dictionary<int, string>()
            : await context.EFInsuranceTypes.AsNoTracking()
                .Where(insuranceType => typeIds.Contains(insuranceType.InsuranceTypeId))
                .ToDictionaryAsync(insuranceType => insuranceType.InsuranceTypeId, insuranceType => insuranceType.InsuranceType, cancellationToken);

        var insurers = await LoadInsurerNamesAsync(context, cancellationToken);
        var rows = new List<DraftRow>();
        foreach (var match in matches)
        {
            var dueDate = KolkataReminderCalendar.ToDateOnly(match.PolicyDueDate);
            if (dueDate == null || !KolkataReminderCalendar.IsOnOrWithin(dueDate.Value, today, KolkataReminderCalendar.DueWindowDays))
                continue;

            rows.Add(new DraftRow
            {
                CustomerId = match.CustomerID,
                PolicyId = match.PolicyId,
                Occasion = NotificationOccasion.Due,
                PremiumDate = dueDate.Value,
                FirstName = match.FirstName ?? string.Empty,
                LastName = match.LastName ?? string.Empty,
                PolicyType = policyTypes.TryGetValue(match.InsuranceTypeID, out var policyType) ? policyType : string.Empty,
                InsurerName = InsurerName(match.Company, insurers),
                PolicyNumber = match.PolicyNumber ?? string.Empty,
                LastPremium = match.GrosssPremium
            });
        }

        return rows;
    }

    private static async Task<List<DraftRow>> LoadOccasionsAsync(EfdbContext context, DateOnly today, CancellationToken cancellationToken)
    {
        var people = await context.EFCustomers.AsNoTracking()
            .Where(customer => customer.IsActive && !customer.IsDeleted && (customer.DOB != null || customer.AnniversaryDate != null))
            .Select(customer => new
            {
                customer.CustomerID,
                customer.FirstName,
                customer.LastName,
                customer.DOB,
                customer.AnniversaryDate
            })
            .ToListAsync(cancellationToken);

        var rows = new List<DraftRow>();
        foreach (var person in people)
        {
            AddOccasion(rows, person.CustomerID, person.FirstName, person.LastName, person.DOB, NotificationOccasion.Birthday, today);
            AddOccasion(rows, person.CustomerID, person.FirstName, person.LastName, person.AnniversaryDate, NotificationOccasion.Anniversary, today);
        }

        return rows;
    }

    private static void AddOccasion(
        List<DraftRow> rows,
        int customerId,
        string? firstName,
        string? lastName,
        DateTime? source,
        NotificationOccasion occasion,
        DateOnly today)
    {
        var monthAndDay = KolkataReminderCalendar.ToDateOnly(source);
        if (monthAndDay == null
            || !KolkataReminderCalendar.TryGetUpcomingOccurrence(monthAndDay.Value, today, KolkataReminderCalendar.OccasionWindowDays, out var occurrence))
        {
            return;
        }

        rows.Add(new DraftRow
        {
            CustomerId = customerId,
            Occasion = occasion,
            PremiumDate = occurrence,
            FirstName = firstName ?? string.Empty,
            LastName = lastName ?? string.Empty
        });
    }

    /// <summary>Loads insurer names keyed by <c>CompanyMaster.CompanyID</c>.</summary>
    private static async Task<Dictionary<int, string>> LoadInsurerNamesAsync(EfdbContext context, CancellationToken cancellationToken)
    {
        var companies = await context.EFCompanies.AsNoTracking()
            .Select(company => new { company.CompanyID, company.CompanyName })
            .ToListAsync(cancellationToken);

        return companies.ToDictionary(
            company => company.CompanyID,
            company => company.CompanyName ?? string.Empty);
    }

    /// <summary>Returns the insurer name for a policy company id, or the id when the company row is missing.</summary>
    private static string InsurerName(int? companyId, IReadOnlyDictionary<int, string> insurers)
    {
        if (companyId is not > 0)
            return string.Empty;

        return insurers.TryGetValue(companyId.Value, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : companyId.Value.ToString(CultureInfo.InvariantCulture);
    }

    private async Task<(QualifiedReminder? Reminder, string? Error)> QualifyAsync(
        EfdbContext context,
        int customerId,
        NotificationOccasion occasion,
        int? policyId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var customer = await context.EFCustomers.AsNoTracking()
            .FirstOrDefaultAsync(item => item.CustomerID == customerId && item.IsActive && !item.IsDeleted, cancellationToken);
        if (customer == null)
            return (null, "Customer not found.");

        if (occasion == NotificationOccasion.Due)
        {
            var policy = await context.EFPolicyDetails.AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.PolicyId == policyId && item.CustomerID == customerId && item.IsActive && !item.IsDeleted,
                    cancellationToken);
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
        string body,
        CancellationToken cancellationToken)
    {
        try
        {
            return await DeliverChannelAsync(context, settings, reminder, channel, label, plan, subject, body, cancellationToken);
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
        string body,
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
                cancellationToken);

        if (existing is { Status: NotificationDeliveryStatus.Sent })
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.AlreadySent, null);

        if (!plan.Allowed)
        {
            await SaveLogAsync(
                context,
                existing,
                reminder,
                policyKey,
                channel,
                NotificationDeliveryStatus.Skipped,
                plan.BlockReason,
                cancellationToken);
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.Skipped, plan.BlockReason);
        }

        if (settings == null)
        {
            var missingReason = channel == NotificationChannel.Email
                ? Constants.CommunicationMessages.EmailNotConfigured
                : Constants.CommunicationMessages.SmsNotConfigured;
            await SaveLogAsync(
                context,
                existing,
                reminder,
                policyKey,
                channel,
                NotificationDeliveryStatus.Failed,
                missingReason,
                cancellationToken);
            return new ReminderChannelAttempt(label, ReminderChannelDisposition.Failed, null);
        }

        var delivery = channel == NotificationChannel.Email
            ? await _emailSender.SendAsync(settings, plan.Address!, subject, body, cancellationToken)
            : await _textMessageSender.SendAsync(settings, plan.Address!, body, cancellationToken);

        var status = delivery.Success ? NotificationDeliveryStatus.Sent : NotificationDeliveryStatus.Failed;
        await SaveLogAsync(
            context,
            existing,
            reminder,
            policyKey,
            channel,
            status,
            delivery.Success ? null : ReminderFailureReason(channel, delivery.ErrorMessage),
            cancellationToken);

        return delivery.Success
            ? new ReminderChannelAttempt(label, ReminderChannelDisposition.Sent, null)
            : new ReminderChannelAttempt(label, ReminderChannelDisposition.Failed, null);
    }

    /// <summary>
    /// Keeps a not-configured result and replaces settings-test failure text before it is stored on the log.
    /// </summary>
    private static string ReminderFailureReason(NotificationChannel channel, string errorMessage)
    {
        if (channel == NotificationChannel.Email)
        {
            return errorMessage == Constants.CommunicationMessages.EmailNotConfigured
                ? Constants.CommunicationMessages.EmailNotConfigured
                : EmailCouldNotBeSent;
        }

        return errorMessage == Constants.CommunicationMessages.SmsNotConfigured
            ? Constants.CommunicationMessages.SmsNotConfigured
            : SmsCouldNotBeSent;
    }

    /// <summary>Inserts or updates the one log row for this customer, policy, channel, occasion, and date.</summary>
    private async Task SaveLogAsync(
        EfdbContext context,
        CustomerNotificationLogEntity? existing,
        QualifiedReminder reminder,
        int policyKey,
        NotificationChannel channel,
        NotificationDeliveryStatus status,
        string? reason,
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

        if (existing == null)
            context.EFCustomerNotificationLogs.Add(row);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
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

    private static string BodyFor(QualifiedReminder reminder)
    {
        var firstName = DisplayFirstName(reminder.Customer.FirstName);
        return reminder.Occasion switch
        {
            NotificationOccasion.Due => CustomerReminderTemplates.RenewalBody(
                firstName,
                DisplayPolicyNumber(reminder.Policy?.PolicyNumber),
                reminder.OccasionDate),
            NotificationOccasion.Birthday => CustomerReminderTemplates.BirthdayBody(firstName),
            _ => CustomerReminderTemplates.AnniversaryBody(firstName)
        };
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
        var clean = OneLine(firstName);
        return clean.Length == 0 ? "Customer" : clean;
    }

    private static string DisplayPolicyNumber(string? policyNumber)
    {
        var clean = OneLine(policyNumber);
        return clean.Length == 0 ? "on file" : clean;
    }

    private static string OneLine(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var parts = value.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var joined = string.Join(' ', parts);
        return joined.Length <= 100 ? joined : joined[..100];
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

    private static bool TryParseOccasion(string? value, out NotificationOccasion occasion)
    {
        occasion = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return Enum.TryParse(value.Trim(), ignoreCase: false, out occasion) && Enum.IsDefined(occasion);
    }

    private static bool TryDecryptCustomerId(string? token, out int customerId)
    {
        customerId = 0;
        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            var plain = Cryptography.DecryptUtf16(token.Trim());
            return int.TryParse(plain, NumberStyles.None, CultureInfo.InvariantCulture, out customerId) && customerId > 0;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    private static int CompareRows(DraftRow left, DraftRow right)
    {
        var byDate = left.PremiumDate.CompareTo(right.PremiumDate);
        if (byDate != 0)
            return byDate;

        var byKind = KindOrder(left.Occasion).CompareTo(KindOrder(right.Occasion));
        if (byKind != 0)
            return byKind;

        var byLast = string.Compare(left.LastName, right.LastName, StringComparison.OrdinalIgnoreCase);
        if (byLast != 0)
            return byLast;

        var byFirst = string.Compare(left.FirstName, right.FirstName, StringComparison.OrdinalIgnoreCase);
        if (byFirst != 0)
            return byFirst;

        return string.Compare(left.PolicyNumber, right.PolicyNumber, StringComparison.OrdinalIgnoreCase);
    }

    private static int KindOrder(NotificationOccasion occasion)
        => occasion switch
        {
            NotificationOccasion.Due => 0,
            NotificationOccasion.Birthday => 1,
            _ => 2
        };

    private static ReminderSendOutcome Blocked(string message)
        => new() { Message = message };

    private sealed class DraftRow
    {
        public int CustomerId { get; init; }
        public int? PolicyId { get; init; }
        public NotificationOccasion Occasion { get; init; }
        public DateOnly PremiumDate { get; init; }
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string PolicyType { get; init; } = string.Empty;
        public string InsurerName { get; init; } = string.Empty;
        public string PolicyNumber { get; init; } = string.Empty;
        public decimal? LastPremium { get; init; }
    }

    private sealed record QualifiedReminder(
        CustomerEntity Customer,
        PolicyDetailsEntity? Policy,
        DateOnly OccasionDate,
        NotificationOccasion Occasion);

    private readonly record struct ChannelPlan(bool Allowed, string? Address, string? BlockReason)
    {
        public static ChannelPlan Allow(string address) => new(true, address, null);
        public static ChannelPlan Skip(string reason) => new(false, null, reason);
    }
}
