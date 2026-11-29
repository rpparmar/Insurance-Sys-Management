using System.Globalization;
using System.Security.Claims;
using Insurancesys.web.Models.Dashboard;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Serves the executive dashboard. Stat tiles and sales charts stay on the static sample.
/// The review list is loaded from the signed-in agency. A reminder is sent only from Send reminder.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = "SuperAdmin,AgencyAdmin,Agent")]
public sealed class DashboardController : Controller
{
    private readonly IDashboardReminderReviewService _review;

    /// <summary>Creates the dashboard for the current cookie session.</summary>
    public DashboardController(IDashboardReminderReviewService review)
    {
        _review = review;
    }

    /// <summary>
    /// Renders the executive dashboard. Does not send email or SMS.
    /// SuperAdmin sees the empty review list and does not open a tenant database.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var sample = DashboardViewModel.CreatePhaseOneSample();
        IReadOnlyList<UpcomingRenewalRowViewModel> items = [];
        if (CanUseTenant())
        {
            var rows = await _review.GetReviewListAsync(cancellationToken);
            items = rows.Select(MapRow).ToArray();
        }

        return View(new DashboardViewModel
        {
            PageTitle = sample.PageTitle,
            Stats = sample.Stats,
            SalesCharts = sample.SalesCharts,
            UpcomingRenewals = new UpcomingRenewalsWidgetViewModel
            {
                ElementId = sample.UpcomingRenewals.ElementId,
                Title = sample.UpcomingRenewals.Title,
                Subtitle = sample.UpcomingRenewals.Subtitle,
                Items = items
            }
        });
    }

    /// <summary>
    /// Sends every channel the clicked row allows. AgencyAdmin and Agent only.
    /// SuperAdmin is rejected before a tenant database is opened.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(
        AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
        Roles = "AgencyAdmin,Agent")]
    public async Task<IActionResult> SendReminder(
        string encryptedCustomerId,
        string occasion,
        int? policyId,
        CancellationToken cancellationToken)
    {
        if (!CanUseTenant())
            return Forbid();

        var outcome = await _review.SendAsync(
            new ReminderSendCommand(encryptedCustomerId, occasion, policyId),
            cancellationToken);

        return Json(new
        {
            success = outcome.Success,
            alreadySent = outcome.AlreadySent,
            message = outcome.Message
        });
    }

    /// <summary>True when the cookie has an agency id and the role can open that tenant.</summary>
    private bool CanUseTenant()
    {
        if (User.IsInRole(nameof(Roles.SuperAdmin)))
            return false;

        var claim = User.FindFirstValue("AgencyId");
        return int.TryParse(claim, NumberStyles.None, CultureInfo.InvariantCulture, out var agencyId) && agencyId > 0;
    }

    private static UpcomingRenewalRowViewModel MapRow(DashboardReminderRow row)
    {
        return new UpcomingRenewalRowViewModel
        {
            SerialNumber = row.SerialNumber,
            PolicyType = row.PolicyType,
            FirstName = row.FirstName,
            LastName = row.LastName,
            InsurerName = row.InsurerName,
            PolicyNumber = row.PolicyNumber,
            PremiumDate = row.PremiumDate,
            LastPremium = row.LastPremium,
            ObligationKind = MapKind(row.Occasion),
            EncryptedCustomerId = row.EncryptedCustomerId,
            PolicyId = row.PolicyId
        };
    }

    private static PremiumObligationKind MapKind(InsuranceSys.Domain.Enums.NotificationOccasion occasion)
        => occasion switch
        {
            InsuranceSys.Domain.Enums.NotificationOccasion.Birthday => PremiumObligationKind.Birthday,
            InsuranceSys.Domain.Enums.NotificationOccasion.Anniversary => PremiumObligationKind.Anniversary,
            _ => PremiumObligationKind.Due
        };
}
