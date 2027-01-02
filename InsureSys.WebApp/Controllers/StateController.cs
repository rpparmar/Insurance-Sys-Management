using AutoMapper;
using Insurancesys.web.Authorization;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Controllers;

/// <summary>Manages state records in the caller's tenant.</summary>
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = CompanyMasterConstants.TenantCompanyRoles)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class StateController(
    IStateService stateService,
    IMapper mapper,
    PermissionOperationAuthorizer operationAuthorizer,
    ICountryService countryService,
    IDropDownBinderService dropDownBinderService) : Controller
{
    private const string FormView = "../Masters/State/AddEditState";

    /// <summary>Opens the management listing.</summary>
    [HttpGet("States")]
    [RequirePermission(Permissions.States.View)]
    public IActionResult StateList() => View("../Masters/State/StateList");

    /// <summary>Returns one authorized grid page and its totals.</summary>
    [HttpPost]
    [RequirePermission(Permissions.States.View)]
    public async Task<IActionResult> GetData()
    {
        var result = await DataTableHelper.BuildGridResponseAsync(Request, stateService.GetAllAsync);
        return Json(result);
    }

    /// <summary>Opens the authorized Add or Edit form.</summary>
    [HttpGet("States/Add")]
    [HttpGet("States/Edit/{id}")]
    [RequirePermission(Permissions.States.View)]
    public async Task<IActionResult> AddEditState()
    {
        var id = TenantMasterOperation.ReadFormRouteId(Request, nameof(StateViewModel.StateID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var model = new StateViewModel { IsActive = true };
        if (id > 0)
        {
            var existing = await LoadEligibleAsync(id.Value);
            if (existing is null)
                return NotFound();

            model = mapper.Map<StateViewModel>(existing);
            model.IsEditMode = true;
        }

        model.CountrySelectList = await GetCountryListAsync(model.CountryID);
        return View(FormView, model);
    }

    /// <summary>Validates and saves the requested create or edit operation.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.States.View)]
    public async Task<IActionResult> SaveState([FromForm] StateViewModel model, [FromForm] bool saveAndExit = true)
    {
        var id = TenantMasterOperation.ReadSaveId(Request, ModelState, nameof(model.StateID), model.StateID, model.IsEditMode);
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var isEdit = id > 0;
        var existing = isEdit ? await LoadEligibleAsync(id!.Value) : null;
        if (isEdit && existing is null)
            return NotFound();

        model.IsEditMode = isEdit;
        var countryId = TenantMasterOperation.ReadRemoteId(Request, nameof(StateViewModel.CountryID));
        if (countryId is not > 0 || countryId != model.CountryID
            || (await countryService.GetByIdAsync(countryId.Value))?.IsActive != true)
            ModelState.AddModelError(nameof(model.CountryID), "Select an active country.");
        if (ModelState.IsValid)
        {
            if (await stateService.FindByNameAsync(model.CountryID, model.StateName, existing?.StateID))
                ModelState.AddModelError(nameof(model.StateName), "State name is already in use for the selected country.");
            if (await stateService.FindByCodeAsync(model.CountryID, model.StateCode, existing?.StateID))
                ModelState.AddModelError(nameof(model.StateCode), "State code is already in use for the selected country.");
        }

        if (!ModelState.IsValid)
        {
            model.CountrySelectList = await GetCountryListAsync(model.CountryID);
            return View(FormView, model);
        }

        var record = existing ?? new StateEntity();
        record.CountryID = model.CountryID;
        record.StateName = model.StateName;
        record.StateCode = model.StateCode;
        record.IsActive = model.IsActive;
        var rowsAffected = isEdit ? await stateService.UpdateAsync(record) : await stateService.AddAsync(record);
        TempData["RowsAffected"] = rowsAffected;
        TempData["Message"] = isEdit
            ? (rowsAffected > 0 ? Constants.SuccessMessages.MsgUpdateSuccess : Constants.ErrorMessages.MsgUpdateFailure)
            : (rowsAffected > 0 ? Constants.SuccessMessages.MsgInsertSuccess : Constants.ErrorMessages.MsgInsertFailure);

        if (saveAndExit)
            return RedirectToAction(nameof(StateList));

        return isEdit
            ? RedirectToAction(nameof(AddEditState), new { id })
            : RedirectToAction(nameof(AddEditState));
    }

    /// <summary>Soft-deletes an eligible record in the current tenant.</summary>
    [HttpDelete]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.States.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!ModelState.IsValid || !TenantMasterOperation.IsValidDeleteId(Request, id) || await LoadEligibleAsync(id) is null)
            return NotFound();

        return await stateService.DeleteAsync(id) > 0 ? Json(true) : Conflict();
    }

    /// <summary>Checks whether the state name is available for the selected operation.</summary>
    [AcceptVerbs("Get", "Post")]
    [RequirePermission(Permissions.States.View)]
    public async Task<IActionResult> IsStateNameExist(string StateName = "")
    {
        var id = TenantMasterOperation.ReadRemoteId(Request, nameof(StateViewModel.StateID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        if (id > 0 && await LoadEligibleAsync(id.Value) is null)
            return NotFound();

        var countryId = TenantMasterOperation.ReadRemoteId(Request, nameof(StateViewModel.CountryID));
        if (countryId is not > 0 || (await countryService.GetByIdAsync(countryId.Value))?.IsActive != true)
            return BadRequest();

        var duplicate = await stateService.FindByNameAsync(countryId.Value, StateName, id > 0 ? id : null);
        return duplicate ? Json("State name is already in use for the selected country.") : Json(true);
    }

    /// <summary>Checks whether the state code is available for the selected operation.</summary>
    [AcceptVerbs("Get", "Post")]
    [RequirePermission(Permissions.States.View)]
    public async Task<IActionResult> IsStateCodeExist(string StateCode = "")
    {
        var id = TenantMasterOperation.ReadRemoteId(Request, nameof(StateViewModel.StateID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        if (id > 0 && await LoadEligibleAsync(id.Value) is null)
            return NotFound();

        var countryId = TenantMasterOperation.ReadRemoteId(Request, nameof(StateViewModel.CountryID));
        if (countryId is not > 0 || (await countryService.GetByIdAsync(countryId.Value))?.IsActive != true)
            return BadRequest();

        var duplicate = await stateService.FindByCodeAsync(countryId.Value, StateCode, id > 0 ? id : null);
        return duplicate ? Json("State code is already in use for the selected country.") : Json(true);
    }

    private Task<IActionResult?> AuthorizeOperationAsync(int? id) =>
        TenantMasterOperation.AuthorizeAsync(this, operationAuthorizer, id, Permissions.States.Create, Permissions.States.Edit);

    private async Task<StateEntity?> LoadEligibleAsync(int id)
    {
        var record = await stateService.GetByIdAsync(id);
        return record is { IsDeleted: false }
            ? record
            : null;
    }

    private async Task<List<SelectListItem>> GetCountryListAsync(int selectedCountryId = 0)
    {
        List<DropdownItemDto> countries = await dropDownBinderService.GetCountryDropdownAsync();
        return countries.Select(x => new SelectListItem
        {
            Value = x.Value,
            Text = x.Text,
            Selected = x.Value == selectedCountryId.ToString()
        }).ToList();
    }
}
