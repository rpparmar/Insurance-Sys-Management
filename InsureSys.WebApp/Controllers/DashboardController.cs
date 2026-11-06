using Insurancesys.web.Models.Dashboard;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Serves the executive dashboard. Stats, sales charts, and the renewals list bind static sample metrics only.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = "SuperAdmin,AgencyAdmin,Agent")]
public sealed class DashboardController : Controller
{
    /// <summary>
    /// Renders the executive dashboard with sample stat tiles, sales column charts, and the upcoming renewals list.
    /// </summary>
    [HttpGet]
    public IActionResult Index()
    {
        return View(DashboardViewModel.CreatePhaseOneSample());
    }
}
