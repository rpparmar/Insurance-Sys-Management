using AutoMapper;
using Insurancesys.web.Authorization;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>Manages country records in the caller's tenant.</summary>
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = CompanyMasterConstants.TenantCompanyRoles)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CountryController(
    ICountryService countryService,
    IMapper mapper,
    PermissionOperationAuthorizer operationAuthorizer) : Controller
{
    private const string FormView = "../Masters/Country/AddEditCountry";

    /// <summary>Opens the management listing.</summary>
    [HttpGet("Countries")]
    [RequirePermission(Permissions.Countries.View)]
    public IActionResult CountryList() => View("../Masters/Country/CountryList");

    /// <summary>Returns one authorized grid page and its totals.</summary>
    [HttpPost]
    [RequirePermission(Permissions.Countries.View)]
    public async Task<IActionResult> GetData()
    {
        var result = await DataTableHelper.BuildGridResponseAsync(Request, countryService.GetAllAsync);
        return Json(result);
    }

    /// <summary>Opens the authorized Add or Edit form.</summary>
    [HttpGet("Countries/Add")]
    [HttpGet("Countries/Edit/{id}")]
    [RequirePermission(Permissions.Countries.View)]
    public async Task<IActionResult> AddEditCountry()
    {
        var id = TenantMasterOperation.ReadFormRouteId(Request, nameof(CountryViewModel.CountryID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var model = new CountryViewModel { IsActive = true };
        if (id > 0)
        {
            var existing = await LoadEligibleAsync(id.Value);
            if (existing is null)
                return NotFound();

            model = mapper.Map<CountryViewModel>(existing);
            model.IsEditMode = true;
        }

        return View(FormView, model);
    }

    /// <summary>Validates and saves the requested create or edit operation.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.Countries.View)]
    public async Task<IActionResult> SaveCountry([FromForm] CountryViewModel model, [FromForm] bool saveAndExit = true)
    {
        var id = TenantMasterOperation.ReadSaveId(Request, ModelState, nameof(model.CountryID), model.CountryID, model.IsEditMode);
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var isEdit = id > 0;
        var existing = isEdit ? await LoadEligibleAsync(id!.Value) : null;
        if (isEdit && existing is null)
            return NotFound();

        model.IsEditMode = isEdit;
        if (ModelState.IsValid)
        {
            if (await countryService.FindByNameAsync(model.CountryName, existing?.CountryID))
                ModelState.AddModelError(nameof(model.CountryName), "Country name is already in use.");
            if (await countryService.FindByCodeAsync(model.CountryCode, existing?.CountryID))
                ModelState.AddModelError(nameof(model.CountryCode), "Country code is already in use.");
        }

        if (!ModelState.IsValid)
        {
            return View(FormView, model);
        }

        var record = existing ?? new CountryEntity();
        record.CountryName = model.CountryName;
        record.CountryCode = model.CountryCode;
        record.IsActive = model.IsActive;
        var rowsAffected = isEdit ? await countryService.UpdateAsync(record) : await countryService.AddAsync(record);
        TempData["RowsAffected"] = rowsAffected;
        TempData["Message"] = isEdit
            ? (rowsAffected > 0 ? Constants.SuccessMessages.MsgUpdateSuccess : Constants.ErrorMessages.MsgUpdateFailure)
            : (rowsAffected > 0 ? Constants.SuccessMessages.MsgInsertSuccess : Constants.ErrorMessages.MsgInsertFailure);

        if (saveAndExit)
            return RedirectToAction(nameof(CountryList));

        return isEdit
            ? RedirectToAction(nameof(AddEditCountry), new { id })
            : RedirectToAction(nameof(AddEditCountry));
    }

    /// <summary>Soft-deletes an eligible record in the current tenant.</summary>
    [HttpDelete]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.Countries.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!ModelState.IsValid || !TenantMasterOperation.IsValidDeleteId(Request, id) || await LoadEligibleAsync(id) is null)
            return NotFound();

        return await countryService.DeleteAsync(id) > 0 ? Json(true) : Conflict();
    }

    /// <summary>Checks whether the country name is available for the selected operation.</summary>
    [AcceptVerbs("Get", "Post")]
    [RequirePermission(Permissions.Countries.View)]
    public async Task<IActionResult> IsCountryNameExist(string CountryName = "")
    {
        var id = TenantMasterOperation.ReadRemoteId(Request, nameof(CountryViewModel.CountryID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        if (id > 0 && await LoadEligibleAsync(id.Value) is null)
            return NotFound();

        var duplicate = await countryService.FindByNameAsync(CountryName, id > 0 ? id : null);
        return duplicate ? Json("Country name is already in use.") : Json(true);
    }

    /// <summary>Checks whether the country code is available for the selected operation.</summary>
    [AcceptVerbs("Get", "Post")]
    [RequirePermission(Permissions.Countries.View)]
    public async Task<IActionResult> IsCountryCodeExist(string CountryCode = "")
    {
        var id = TenantMasterOperation.ReadRemoteId(Request, nameof(CountryViewModel.CountryID));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        if (id > 0 && await LoadEligibleAsync(id.Value) is null)
            return NotFound();

        var duplicate = await countryService.FindByCodeAsync(CountryCode, id > 0 ? id : null);
        return duplicate ? Json("Country code is already in use.") : Json(true);
    }

    private Task<IActionResult?> AuthorizeOperationAsync(int? id) =>
        TenantMasterOperation.AuthorizeAsync(this, operationAuthorizer, id, Permissions.Countries.Create, Permissions.Countries.Edit);

    private async Task<CountryEntity?> LoadEligibleAsync(int id)
    {
        var record = await countryService.GetByIdAsync(id);
        return record is { IsDeleted: false }
            ? record
            : null;
    }
}
