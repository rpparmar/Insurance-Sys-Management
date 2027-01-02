using Insurancesys.web.Authorization;
using Insurancesys.web.CustomerImport;
using Insurancesys.web.Helper;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Uploads one customer and policy workbook for the signed-in agency under granular permissions.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = CompanyMasterConstants.TenantCompanyRoles)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CustomerImportController : Controller
{
    #region Fields & Constants

    private const string MissingViewContactForImportMessage =
        "Upload requires View Contact Details permission because the workbook checks for existing customers by mobile number and first name.";

    private readonly ICustomerImportService _importService;
    private readonly ICurrentUserPermissionService _permissions;

    #endregion

    #region Constructor

    /// <summary>Creates the controller.</summary>
    public CustomerImportController(
        ICustomerImportService importService,
        ICurrentUserPermissionService permissions)
    {
        _importService = importService;
        _permissions = permissions;
    }

    #endregion

    #region Public API Endpoints

    /// <summary>Renders the upload page with capability notices from the current request snapshot.</summary>
    [HttpGet]
    [RequirePermission(Permissions.Customers.Import)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewBag.CanDownloadTemplate = (await _permissions.CheckAsync(Permissions.Customers.DownloadImportTemplate, cancellationToken)).IsAllowed;
        ViewBag.CanViewContactDetails = (await _permissions.CheckAsync(Permissions.Customers.ViewContactDetails, cancellationToken)).IsAllowed;
        ViewBag.CanImportPolicies = (await _permissions.CheckAsync(Permissions.Policies.Create, cancellationToken)).IsAllowed;
        ViewBag.CanEditPremium = (await _permissions.CheckAsync(Permissions.Policies.EditPremium, cancellationToken)).IsAllowed;
        ViewBag.CanEditPayment = (await _permissions.CheckAsync(Permissions.Policies.EditPayment, cancellationToken)).IsAllowed;
        return View();
    }

    /// <summary>
    /// Imports one xlsx workbook for the signed-in agency.
    /// Enforces ViewContactDetails before parsing because deduplication matches on mobile and first name.
    /// </summary>
    [HttpPost]
    [RequirePermission(Permissions.Customers.Import)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        var agencyId = User.GetAgencyId();
        var userId = User.GetCreatorAgencyUserId();
        if (agencyId is null || userId is null)
            return ImportRejected(Constants.CustomerImport.Messages.CallerMissing);

        var contactDecision = await _permissions.CheckAsync(Permissions.Customers.ViewContactDetails, cancellationToken);
        if (!contactDecision.IsAllowed)
        {
            var denied = contactDecision.Outcome == PermissionDecisionOutcome.Unavailable
                ? contactDecision
                : PermissionDecision.Deny(Permissions.Customers.ViewContactDetails, MissingViewContactForImportMessage);
            HttpContext.Items[PermissionAuthorizationConstants.DecisionItemKey] = denied;
            var status = denied.Outcome == PermissionDecisionOutcome.Unavailable
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status403Forbidden;
            var message = denied.Outcome == PermissionDecisionOutcome.Unavailable
                ? PermissionAuthorizationMessages.Unavailable
                : MissingViewContactForImportMessage;
            return StatusCode(status, new
            {
                outcome = denied.Outcome == PermissionDecisionOutcome.Unavailable ? "unavailable" : "forbidden",
                success = false,
                imported = 0,
                skipped = 0,
                message,
                errors = new[] { message }
            });
        }

        var importPermissions = new CustomerImportPermissions(
            CanImportPolicies: (await _permissions.CheckAsync(Permissions.Policies.Create, cancellationToken)).IsAllowed,
            CanEditPremium: (await _permissions.CheckAsync(Permissions.Policies.EditPremium, cancellationToken)).IsAllowed,
            CanEditPayment: (await _permissions.CheckAsync(Permissions.Policies.EditPayment, cancellationToken)).IsAllowed);

        var outcome = await _importService.ImportAsync(file, agencyId.Value, userId.Value, importPermissions, cancellationToken);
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
