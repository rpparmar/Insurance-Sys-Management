using System.Globalization;
using System.Security.Claims;
using Insurancesys.web.Helper;
using Insurancesys.web.Models.Common;
using Insurancesys.web.Models.Dashboard;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Serves the executive dashboard. Tiles and sales charts load from the tenant for AgencyAdmin and Agent.
/// SuperAdmin sees zeros and empty charts. The two review grids load from their own posts.
/// A reminder is sent only from Send reminder.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = "SuperAdmin,AgencyAdmin,Agent")]
public sealed class DashboardController : Controller
{
    private readonly IDashboardReminderReviewService _review;
    private readonly IDashboardReviewGridService _grids;
    private readonly IDashboardOverviewService _overview;

    /// <summary>Creates the dashboard for the current cookie session.</summary>
    public DashboardController(
        IDashboardReminderReviewService review,
        IDashboardReviewGridService grids,
        IDashboardOverviewService overview)
    {
        _review = review;
        _grids = grids;
        _overview = overview;
    }

    /// <summary>
    /// Renders the executive dashboard. Does not send email or SMS.
    /// AgencyAdmin and Agent load tiles and charts from the tenant. SuperAdmin does not open a tenant database.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var window = DashboardOverviewWindow.ForUtcNow(DateTime.UtcNow);
        if (!CanUseTenant())
            return View(DashboardViewModel.FromOverview(null, window));

        var overview = await _overview.GetOverviewAsync(window);
        return View(DashboardViewModel.FromOverview(overview, window));
    }

    /// <summary>
    /// Returns policies due in the next 30 days.
    /// SuperAdmin receives an empty grid and no tenant database is opened.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> PolicyRenewals()
    {
        if (!CanUseTenant())
            return Json(new DataTableResponse());

        var result = await DataTableHelper.BuildGridResponseAsync(
            Request,
            _grids.GetPolicyRenewalsAsync,
            _ => KolkataGridParameters(KolkataReminderCalendar.DueWindowDays));
        return Json(result);
    }

    /// <summary>
    /// Returns birthdays and anniversaries in the next 7 days.
    /// Birthday and Anniversary are passed through. Any other posted value, including empty, is an empty string.
    /// SuperAdmin receives an empty grid and no tenant database is opened.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Occasions()
    {
        if (!CanUseTenant())
            return Json(new DataTableResponse());

        var occasionFilter = ReadOccasionFilter(Request);
        var result = await DataTableHelper.BuildGridResponseAsync(
            Request,
            _grids.GetOccasionsAsync,
            _ => KolkataGridParameters(KolkataReminderCalendar.OccasionWindowDays, occasionFilter));
        return Json(result);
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

    /// <summary>
    /// Kolkata business date and window length for a dashboard grid.
    /// These values are not taken from the request.
    /// </summary>
    private static IDictionary<string, object> KolkataGridParameters(int windowDays, string? occasionFilter = null)
    {
        var today = KolkataReminderCalendar.Today(DateTime.UtcNow);
        var parameters = new Dictionary<string, object>
        {
            ["@AsOfDate"] = today.ToDateTime(TimeOnly.MinValue),
            ["@WindowDays"] = windowDays
        };

        if (occasionFilter is not null)
            parameters["@OccasionFilter"] = occasionFilter;

        return parameters;
    }

    /// <summary>
    /// Reads the occasions select. Only Birthday and Anniversary are kept; anything else is empty.
    /// </summary>
    private static string ReadOccasionFilter(HttpRequest request)
    {
        var raw = DataTableHelper.SearchSortValue(request.Form, "occasionFilter");
        if (raw is "Birthday" or "Anniversary")
            return raw;

        return string.Empty;
    }
}
