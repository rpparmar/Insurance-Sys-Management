using AutoMapper;
using Insurancesys.web.Authorization;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>Manages lead status records in the caller's tenant.</summary>
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = CompanyMasterConstants.TenantCompanyRoles)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class LeadStatusController(
    ILeadStatusService leadStatusService,
    IMapper mapper,
    PermissionOperationAuthorizer operationAuthorizer) : Controller
{
    private const string FormView = "../Masters/LeadStatus/AddEditLeadStatus";

    /// <summary>Opens the management listing.</summary>
    [HttpGet("LeadStatus")]
    [RequirePermission(Permissions.LeadStatuses.View)]
    public IActionResult LeadStatusList() => View("../Masters/LeadStatus/LeadStatusList");

    /// <summary>Returns one authorized grid page and its totals.</summary>
    [HttpPost]
    [RequirePermission(Permissions.LeadStatuses.View)]
    public async Task<IActionResult> GetData()
    {
        var result = await DataTableHelper.BuildGridResponseAsync(Request, leadStatusService.GetAllAsync);
        return Json(result);
    }

    /// <summary>Opens the authorized Add or Edit form.</summary>
    [HttpGet("LeadStatus/Add")]
    [HttpGet("LeadStatus/Edit/{id}")]
    [RequirePermission(Permissions.LeadStatuses.View)]
    public async Task<IActionResult> AddEditLeadStatus()
    {
        var id = TenantMasterOperation.ReadFormRouteId(Request, nameof(LeadStatusViewModel.LeadStatusID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var model = new LeadStatusViewModel { IsActive = true };
        if (id > 0)
        {
            var existing = await LoadEligibleAsync(id.Value);
            if (existing is null)
                return NotFound();

            model = mapper.Map<LeadStatusViewModel>(existing);
            model.IsEditMode = true;
        }

        return View(FormView, model);
    }

    /// <summary>Validates and saves the requested create or edit operation.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.LeadStatuses.View)]
    public async Task<IActionResult> SaveLeadStatus([FromForm] LeadStatusViewModel model, [FromForm] bool saveAndExit = true)
    {
        var id = TenantMasterOperation.ReadSaveId(Request, ModelState, nameof(model.LeadStatusID), model.LeadStatusID, model.IsEditMode);
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var isEdit = id > 0;
        var existing = isEdit ? await LoadEligibleAsync(id!.Value) : null;
        if (isEdit && existing is null)
            return NotFound();

        model.IsEditMode = isEdit;
        if (ModelState.IsValid)
        {
            if (await leadStatusService.FindByNameAsync(model.LeadStatus, existing?.LeadStatusID))
                ModelState.AddModelError(nameof(model.LeadStatus), "Lead status is already in use.");
        }

        if (!ModelState.IsValid)
        {
            return View(FormView, model);
        }

        var record = existing ?? new LeadStatusEntity { AgencyID = User.GetAgencyId() };
        record.LeadStatus = model.LeadStatus;
        record.IsActive = model.IsActive;
        var rowsAffected = isEdit ? await leadStatusService.UpdateAsync(record) : await leadStatusService.AddAsync(record);
        TempData["RowsAffected"] = rowsAffected;
        TempData["Message"] = isEdit
            ? (rowsAffected > 0 ? Constants.SuccessMessages.MsgUpdateSuccess : Constants.ErrorMessages.MsgUpdateFailure)
            : (rowsAffected > 0 ? Constants.SuccessMessages.MsgInsertSuccess : Constants.ErrorMessages.MsgInsertFailure);

        if (saveAndExit)
            return RedirectToAction(nameof(LeadStatusList));

        return isEdit
            ? RedirectToAction(nameof(AddEditLeadStatus), new { id })
            : RedirectToAction(nameof(AddEditLeadStatus));
    }

    /// <summary>Soft-deletes an eligible record in the current tenant.</summary>
    [HttpDelete]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.LeadStatuses.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!ModelState.IsValid || !TenantMasterOperation.IsValidDeleteId(Request, id) || await LoadEligibleAsync(id) is null)
            return NotFound();

        return await leadStatusService.DeleteAsync(id) > 0 ? Json(true) : Conflict();
    }

    /// <summary>Checks whether the lead status is available for the selected operation.</summary>
    [AcceptVerbs("Get", "Post")]
    [RequirePermission(Permissions.LeadStatuses.View)]
    public async Task<IActionResult> IsLeadStatusExist(string LeadStatus = "")
    {
        var id = TenantMasterOperation.ReadRemoteId(Request, nameof(LeadStatusViewModel.LeadStatusID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        if (id > 0 && await LoadEligibleAsync(id.Value) is null)
            return NotFound();

        var duplicate = await leadStatusService.FindByNameAsync(LeadStatus, id > 0 ? id : null);
        return duplicate ? Json("Lead status is already in use.") : Json(true);
    }

    private Task<IActionResult?> AuthorizeOperationAsync(int? id) =>
        TenantMasterOperation.AuthorizeAsync(this, operationAuthorizer, id, Permissions.LeadStatuses.Create, Permissions.LeadStatuses.Edit);

    private async Task<LeadStatusEntity?> LoadEligibleAsync(int id)
    {
        var record = await leadStatusService.GetByIdAsync(id);
        return record is { IsDeleted: false } && TenantMasterOperation.IsAgencyRow(record.AgencyID, User.GetAgencyId())
            ? record
            : null;
    }
}
