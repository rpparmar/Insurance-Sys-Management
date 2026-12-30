using AutoMapper;
using Insurancesys.web.Authorization;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Company Master endpoints. AgencyAdmin keeps own-agency access. Eligible Agents need the matching catalogue permission.
/// SuperAdmin is excluded from this tenant surface.
/// </summary>
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = CompanyMasterConstants.TenantCompanyRoles)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CompanyController : Controller
{
    private readonly ICompanyService _companyService;
    private readonly IMapper _mapper;
    private readonly PermissionOperationAuthorizer _permissionOperationAuthorizer;

    /// <summary>
    /// Creates the controller with the company service, mapper, and current-user permission authorizer.
    /// </summary>
    public CompanyController(
        ICompanyService companyService,
        IMapper mapper,
        PermissionOperationAuthorizer permissionOperationAuthorizer)
    {
        _companyService = companyService;
        _mapper = mapper;
        _permissionOperationAuthorizer = permissionOperationAuthorizer;
    }

    #region Public API Endpoints

    /// <summary>
    /// Opens the Company Master listing. Requires Companies.View.
    /// </summary>
    [Route("Companies")]
    [RequirePermission(Permissions.Companies.View)]
    public IActionResult CompanyList()
    {
        return View("../Masters/Company/CompanyList");
    }

    /// <summary>
    /// Returns the Company Master grid page, totals, and rows. Requires Companies.View.
    /// </summary>
    [HttpPost]
    [RequirePermission(Permissions.Companies.View)]
    public async Task<IActionResult> GetData()
    {
        var result = await DataTableHelper.BuildGridResponseAsync(Request, _companyService.GetAllAsync);
        return Json(result);
    }

    /// <summary>
    /// Opens the add or edit form. Create and Edit are selected from the route identifier, not from a posted flag.
    /// </summary>
    [HttpGet("Companies/Add")]
    [HttpGet("Companies/Edit/{id}")]
    public async Task<IActionResult> AddEditCompany(string id = "")
    {
        if (!TryResolveFormIntent(id, out var isEdit, out var companyId))
        {
            var editDecision = await AuthorizeCreateOrEditAsync(isEdit: true).ConfigureAwait(false);
            if (!editDecision.IsAllowed)
                return await DenyPermissionAsync(editDecision).ConfigureAwait(false);

            SetTempDataForNoRecord();
            ClearOriginalCompanyName();
            return RedirectToAction(nameof(CompanyList));
        }

        var operationDecision = await AuthorizeCreateOrEditAsync(isEdit).ConfigureAwait(false);
        if (!operationDecision.IsAllowed)
            return await DenyPermissionAsync(operationDecision).ConfigureAwait(false);

        var model = new CompanyViewModel();
        if (isEdit)
        {
            var company = await LoadEligibleCompanyAsync(companyId).ConfigureAwait(false);
            if (company == null)
            {
                SetTempDataForNoRecord();
                ClearOriginalCompanyName();
                return RedirectToAction(nameof(CompanyList));
            }

            model = _mapper.Map<CompanyViewModel>(company);
            HttpContext.Session.SetString(CompanyMasterConstants.OriginalCompanyNameSessionKey, model.CompanyName);
            model.IsEditMode = true;
        }
        else
        {
            model.IsEditMode = false;
            model.IsActive = true;
            ClearOriginalCompanyName();
        }

        return View("../Masters/Company/AddEditCompany", model);
    }

    /// <summary>
    /// Inserts or updates a company. The stored identifier, not the posted mode flag, selects Create or Edit.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCompany(CompanyViewModel model, bool saveAndExit = true)
    {
        if (!TryResolveSaveIntent(model, out var isEdit))
        {
            var viewDecision = await _permissionOperationAuthorizer
                .AuthorizeAsync(Permissions.Companies.View, HttpContext.RequestAborted)
                .ConfigureAwait(false);
            if (!viewDecision.IsAllowed)
                return await DenyPermissionAsync(viewDecision).ConfigureAwait(false);

            ModelState.AddModelError(string.Empty, CompanyMasterMessages.InvalidCompanyIdentifier);
            return View("../Masters/Company/AddEditCompany", model);
        }

        var operationDecision = await AuthorizeCreateOrEditAsync(isEdit).ConfigureAwait(false);
        if (!operationDecision.IsAllowed)
            return await DenyPermissionAsync(operationDecision).ConfigureAwait(false);

        CompanyEntity? existingCompany = null;
        if (isEdit)
        {
            existingCompany = await LoadEligibleCompanyAsync(model.CompanyID).ConfigureAwait(false);
            if (existingCompany == null)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(CompanyList));
            }
        }

        if (!ModelState.IsValid)
        {
            model.IsEditMode = isEdit;
            return View("../Masters/Company/AddEditCompany", model);
        }

        if (isEdit)
        {
            existingCompany!.CompanyName = model.CompanyName;
            existingCompany.IsActive = model.IsActive;
            var rowsAffected = await _companyService.UpdateAsync(existingCompany).ConfigureAwait(false);
            TempData["RowsAffected"] = rowsAffected;
            TempData["Message"] = rowsAffected > 0
                ? Constants.SuccessMessages.MsgUpdateSuccess
                : Constants.ErrorMessages.MsgUpdateFailure;
        }
        else
        {
            var company = new CompanyEntity
            {
                CompanyName = model.CompanyName,
                IsActive = model.IsActive,
                IsDeleted = false,
                AgencyID = User.GetAgencyId()
            };
            var rowsAffected = await _companyService.AddAsync(company).ConfigureAwait(false);
            TempData["RowsAffected"] = rowsAffected;
            TempData["Message"] = rowsAffected > 0
                ? Constants.SuccessMessages.MsgInsertSuccess
                : Constants.ErrorMessages.MsgInsertFailure;
        }

        if (saveAndExit)
            return RedirectToAction(nameof(CompanyList));

        if (isEdit)
            return RedirectToAction(nameof(AddEditCompany), new RouteValueDictionary(new { id = model.CompanyID }));

        return RedirectToAction(nameof(AddEditCompany));
    }

    /// <summary>
    /// Soft-deletes one eligible company. Requires Companies.Delete and a valid anti-forgery token.
    /// </summary>
    [HttpDelete]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.Companies.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        if (id <= 0)
            return new JsonResult(false);

        var company = await LoadEligibleCompanyAsync(id).ConfigureAwait(false);
        if (company == null)
            return new JsonResult(false);

        var status = Convert.ToBoolean(await _companyService.DeleteAsync(id).ConfigureAwait(false));
        return new JsonResult(status);
    }

    /// <summary>
    /// Remote duplicate-name check for the add or edit form. The session edit context selects Create or Edit.
    /// </summary>
    [AcceptVerbs("Get", "Post")]
    public async Task<IActionResult> IsCompanyExist(string CompanyName = "", int CompanyID = 0)
    {
        var originalCompanyName = HttpContext.Session.GetString(CompanyMasterConstants.OriginalCompanyNameSessionKey) ?? string.Empty;
        var isEdit = !string.IsNullOrEmpty(originalCompanyName);
        if (!isEdit && CompanyID > 0)
        {
            var existingCompany = await LoadEligibleCompanyAsync(CompanyID).ConfigureAwait(false);
            isEdit = existingCompany != null;
        }

        var operationDecision = await AuthorizeCreateOrEditAsync(isEdit).ConfigureAwait(false);
        if (!operationDecision.IsAllowed)
            return await DenyPermissionAsync(operationDecision).ConfigureAwait(false);

        var isExist = await _companyService.FindByNameAsync(CompanyName).ConfigureAwait(false);
        if (isEdit && !string.Equals(originalCompanyName, CompanyName) && isExist)
            return Json($"Company name '{CompanyName}' is already in use.");
        if (!isEdit && isExist)
            return Json($"Company name '{CompanyName}' is already in use.");

        return Json(true);
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Selects create or edit from the validated route identifier.
    /// An empty identifier is a create. A positive integer is an edit. Any other value is a failed edit, not a create.
    /// </summary>
    private static bool TryResolveFormIntent(string? id, out bool isEdit, out int companyId)
    {
        isEdit = false;
        companyId = 0;
        if (string.IsNullOrWhiteSpace(id))
            return true;

        if (!int.TryParse(id, out companyId) || companyId <= 0)
            return false;

        isEdit = true;
        return true;
    }

    /// <summary>
    /// Selects create or edit from the posted identifier and mode. Conflicting combinations are rejected.
    /// A failed edit never falls back to create.
    /// </summary>
    private static bool TryResolveSaveIntent(CompanyViewModel model, out bool isEdit)
    {
        isEdit = false;
        if (model.CompanyID < 0)
            return false;

        if (model.CompanyID == 0)
            return !model.IsEditMode;

        if (!model.IsEditMode)
            return false;

        isEdit = true;
        return true;
    }

    /// <summary>
    /// Checks Companies.Create or Companies.Edit for the current caller.
    /// </summary>
    private Task<PermissionDecision> AuthorizeCreateOrEditAsync(bool isEdit) =>
        _permissionOperationAuthorizer.AuthorizeSelectedOperationAsync(
            new PermissionOperationSelection
            {
                IsCreate = !isEdit,
                IsEdit = isEdit,
                CreatePermissionCode = Permissions.Companies.Create,
                EditPermissionCode = Permissions.Companies.Edit
            },
            HttpContext.RequestAborted);

    /// <summary>
    /// Loads a non-deleted company that belongs to the current agency. Legacy rows with a null AgencyID stay eligible.
    /// </summary>
    private async Task<CompanyEntity?> LoadEligibleCompanyAsync(int companyId)
    {
        var company = await _companyService.GetByIdAsync(companyId).ConfigureAwait(false);
        if (company == null || company.IsDeleted)
            return null;

        var agencyId = User.GetAgencyId();
        if (agencyId is not > 0)
            return null;

        if (company.AgencyID is > 0 && company.AgencyID != agencyId)
            return null;

        return company;
    }

    /// <summary>
    /// Writes the Phase 11C denial, challenge, or unavailable response for an imperative check.
    /// </summary>
    private async Task<IActionResult> DenyPermissionAsync(PermissionDecision decision)
    {
        HttpContext.Items[PermissionAuthorizationConstants.DecisionItemKey] = decision;
        Response.Headers.CacheControl = CompanyMasterMessages.NoStoreCacheControl;

        if (PermissionRequestClassifier.PrefersMachineReadableResponse(HttpContext))
        {
            await PermissionAuthorizationResponseWriter.WriteFailureAsync(HttpContext, decision).ConfigureAwait(false);
            return new EmptyResult();
        }

        if (decision.Outcome == PermissionDecisionOutcome.Unavailable)
        {
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return Content(PermissionAuthorizationMessages.Unavailable);
        }

        if (decision.Outcome == PermissionDecisionOutcome.Unauthenticated
            || User.Identity?.IsAuthenticated != true)
        {
            return Challenge(CookieAuthenticationDefaults.AuthenticationScheme);
        }

        return Forbid(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Clears the edit-form company name stored for remote validation.
    /// </summary>
    private void ClearOriginalCompanyName() =>
        HttpContext.Session.SetString(CompanyMasterConstants.OriginalCompanyNameSessionKey, string.Empty);

    /// <summary>
    /// Stores the existing no-record listing message.
    /// </summary>
    private void SetTempDataForNoRecord()
    {
        TempData["RowsAffected"] = 0;
        TempData["Message"] = Constants.AlertMessages.MsgNoRecords;
    }

    #endregion
}
