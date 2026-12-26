using System.Globalization;
using System.Security.Cryptography;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using InsuranceSys.Infrastructure.Messaging;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.AspNetCore.Http;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>
/// Loads the dashboard review list from the signed-in agency and sends a reminder only when asked.
/// </summary>
public sealed class DashboardReminderReviewRepository : SharedEFdbContextRepositoryBase, IDashboardReminderReviewService
{
    private readonly ReminderCandidateQuery _candidateQuery;
    private readonly ReminderDeliveryService _delivery;
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>Creates the review repository for the current request's tenant.</summary>
    public DashboardReminderReviewRepository(
        IEFdbContextProvider contextProvider,
        ReminderCandidateQuery candidateQuery,
        ReminderDeliveryService delivery,
        IHttpContextAccessor httpContextAccessor)
        : base(contextProvider)
    {
        _candidateQuery = candidateQuery;
        _delivery = delivery;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DashboardReminderRow>> GetReviewListAsync(CancellationToken cancellationToken = default)
    {
        if (!HasTenantAgency())
            return [];

        var today = KolkataReminderCalendar.Today(DateTime.UtcNow);
        var context = await GetContextAsync();
        var combined = await _candidateQuery.LoadAsync(context, today, cancellationToken);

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
                PremiumDate = draft.OccasionDate,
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
            return new ReminderSendOutcome { Message = "You cannot send reminders from this account." };

        if (!TryParseOccasion(command.Occasion, out var occasion))
            return new ReminderSendOutcome { Message = "This reminder cannot be sent." };

        if (occasion == NotificationOccasion.Due && command.PolicyId is not > 0)
            return new ReminderSendOutcome { Message = "This reminder cannot be sent." };

        if (!TryDecryptCustomerId(command.EncryptedCustomerId, out var customerId))
            return new ReminderSendOutcome { Message = "Invalid customer reference." };

        var today = KolkataReminderCalendar.Today(DateTime.UtcNow);
        var context = await GetContextAsync();
        return await _delivery.SendAsync(
            context,
            customerId,
            occasion,
            command.PolicyId,
            today,
            automaticRetry: false,
            maxAttempts: 1,
            cancellationToken);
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
}
