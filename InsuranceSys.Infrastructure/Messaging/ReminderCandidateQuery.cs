using System.Globalization;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Loads due policies and upcoming occasions with the same windows as the dashboard review list.
/// </summary>
public sealed class ReminderCandidateQuery
{
    /// <summary>Loads every candidate for <paramref name="today"/> from the supplied tenant context.</summary>
    public async Task<IReadOnlyList<ReminderCandidate>> LoadAsync(
        EfdbContext context,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var dueRows = await LoadDuePoliciesAsync(context, today, cancellationToken).ConfigureAwait(false);
        var occasionRows = await LoadOccasionsAsync(context, today, cancellationToken).ConfigureAwait(false);
        var combined = new List<ReminderCandidate>(dueRows.Count + occasionRows.Count);
        combined.AddRange(dueRows);
        combined.AddRange(occasionRows);
        combined.Sort(CompareRows);
        return combined;
    }

    private static async Task<List<ReminderCandidate>> LoadDuePoliciesAsync(
        EfdbContext context,
        DateOnly today,
        CancellationToken cancellationToken)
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
            }).ToListAsync(cancellationToken).ConfigureAwait(false);

        var typeIds = matches.Select(match => match.InsuranceTypeID).Distinct().ToList();
        var policyTypes = typeIds.Count == 0
            ? new Dictionary<int, string>()
            : await context.EFInsuranceTypes.AsNoTracking()
                .Where(insuranceType => typeIds.Contains(insuranceType.InsuranceTypeId))
                .ToDictionaryAsync(insuranceType => insuranceType.InsuranceTypeId, insuranceType => insuranceType.InsuranceType, cancellationToken)
                .ConfigureAwait(false);

        var insurers = await LoadInsurerNamesAsync(context, cancellationToken).ConfigureAwait(false);
        var rows = new List<ReminderCandidate>();
        foreach (var match in matches)
        {
            var dueDate = KolkataReminderCalendar.ToDateOnly(match.PolicyDueDate);
            if (dueDate == null || !KolkataReminderCalendar.IsOnOrWithin(dueDate.Value, today, KolkataReminderCalendar.DueWindowDays))
                continue;

            rows.Add(new ReminderCandidate
            {
                CustomerId = match.CustomerID,
                PolicyId = match.PolicyId,
                Occasion = NotificationOccasion.Due,
                OccasionDate = dueDate.Value,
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

    private static async Task<List<ReminderCandidate>> LoadOccasionsAsync(
        EfdbContext context,
        DateOnly today,
        CancellationToken cancellationToken)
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
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var rows = new List<ReminderCandidate>();
        foreach (var person in people)
        {
            AddOccasion(rows, person.CustomerID, person.FirstName, person.LastName, person.DOB, NotificationOccasion.Birthday, today);
            AddOccasion(rows, person.CustomerID, person.FirstName, person.LastName, person.AnniversaryDate, NotificationOccasion.Anniversary, today);
        }

        return rows;
    }

    private static void AddOccasion(
        List<ReminderCandidate> rows,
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

        rows.Add(new ReminderCandidate
        {
            CustomerId = customerId,
            Occasion = occasion,
            OccasionDate = occurrence,
            FirstName = firstName ?? string.Empty,
            LastName = lastName ?? string.Empty
        });
    }

    private static async Task<Dictionary<int, string>> LoadInsurerNamesAsync(EfdbContext context, CancellationToken cancellationToken)
    {
        var companies = await context.EFCompanies.AsNoTracking()
            .Select(company => new { company.CompanyID, company.CompanyName })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return companies.ToDictionary(
            company => company.CompanyID,
            company => company.CompanyName ?? string.Empty);
    }

    private static string InsurerName(int? companyId, IReadOnlyDictionary<int, string> insurers)
    {
        if (companyId is not > 0)
            return string.Empty;

        return insurers.TryGetValue(companyId.Value, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : companyId.Value.ToString(CultureInfo.InvariantCulture);
    }

    private static int CompareRows(ReminderCandidate left, ReminderCandidate right)
    {
        var byDate = left.OccasionDate.CompareTo(right.OccasionDate);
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
}
