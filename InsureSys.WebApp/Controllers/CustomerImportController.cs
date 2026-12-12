using Insurancesys.web.CustomerImport;
using Insurancesys.web.Helper;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Enums;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// AgencyAdmin page that uploads one customer and policy workbook.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = nameof(Roles.AgencyAdmin))]
public class CustomerImportController : Controller
{
    #region Fields & Constants

    private readonly ICustomerImportService _importService;

    #endregion

    #region Constructor

    /// <summary>Creates the controller.</summary>
    public CustomerImportController(ICustomerImportService importService)
    {
        _importService = importService;
    }

    #endregion

    #region Public API Endpoints

    /// <summary>Renders the upload page.</summary>
    [HttpGet]
    public IActionResult Index() => View();

    /// <summary>
    /// Imports one xlsx workbook for the signed-in agency.
    /// Returns imported and skipped counts plus any row errors.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        var agencyId = User.GetAgencyId();
        var userId = User.GetCreatorAgencyUserId();
        if (agencyId is null || userId is null)
            return ImportRejected(Constants.CustomerImport.Messages.CallerMissing);

        var outcome = await _importService.ImportAsync(file, agencyId.Value, userId.Value, cancellationToken);
        return Json(new
        {
            success = outcome.Success,
            imported = outcome.Imported,
            skipped = outcome.Skipped,
            errors = outcome.Errors
        });
    }

    #endregion

    #region Private Helpers

    /// <summary>Returns the import JSON shape for a request that was not processed.</summary>
    private IActionResult ImportRejected(string message) =>
        Json(new
        {
            success = false,
            imported = 0,
            skipped = 0,
            errors = new[] { message }
        });

    #endregion
}
