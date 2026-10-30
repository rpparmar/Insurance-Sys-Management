using Insurancesys.web.Models.Dashboard;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Serves the executive dashboard. Phase 1 binds static sample metrics only.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = "SuperAdmin,AgencyAdmin,Agent")]
public sealed class DashboardController : Controller
{
    /// <summary>
    /// Renders the executive dashboard with the Phase 1 stat tiles.
    /// </summary>
    [HttpGet]
    public IActionResult Index()
    {
        return View(DashboardViewModel.CreatePhaseOneSample());
    }
}
