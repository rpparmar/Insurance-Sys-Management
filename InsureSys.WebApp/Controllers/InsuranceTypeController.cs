using AutoMapper;
using Insurancesys.web.Authorization;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Permissions;
using InsuranceSys.Domain.PolicyForms;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Controllers;

/// <summary>Manages insurance type records in the caller's tenant.</summary>
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = CompanyMasterConstants.TenantCompanyRoles)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class InsuranceTypeController(
    IInsuranceTypeService insuranceTypeService,
    IMapper mapper,
    PermissionOperationAuthorizer operationAuthorizer,
    IDropDownBinderService dropDownBinderService,
    IPolicyFormResolver policyFormResolver) : Controller
{
    private const string FormView = "../Masters/InsuranceType/AddEditInsuranceType";

    /// <summary>Opens the management listing.</summary>
    [HttpGet("InsuranceTypes")]
    [RequirePermission(Permissions.InsuranceTypes.View)]
    public IActionResult InsuranceTypeList() => View("../Masters/InsuranceType/InsuranceTypeList");

    /// <summary>Returns one authorized grid page and its totals.</summary>
    [HttpPost]
    [RequirePermission(Permissions.InsuranceTypes.View)]
    public async Task<IActionResult> GetData()
    {
        var result = await DataTableHelper.BuildGridResponseAsync(Request, insuranceTypeService.GetAllAsync);
        return Json(result);
    }

    /// <summary>Opens the authorized Add or Edit form.</summary>
    [HttpGet("InsuranceType/Add")]
    [HttpGet("InsuranceType/Edit/{id}")]
    [RequirePermission(Permissions.InsuranceTypes.View)]
    public async Task<IActionResult> AddEditInsuranceType()
    {
        var id = TenantMasterOperation.ReadFormRouteId(Request, nameof(InsuranceTypeViewModel.InsuranceTypeId));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var model = new InsuranceTypeViewModel { IsActive = true, InsuranceTypeCode = PolicyFormCatalog.StandardKey, IconClass = PolicyFormCatalog.DefaultIconClass };
        if (id > 0)
        {
            var existing = await LoadEligibleAsync(id.Value, includeAssociations: true);
            if (existing is null)
                return NotFound();

            model = mapper.Map<InsuranceTypeViewModel>(existing);
            model.IsEditMode = true;
            HydrateTemplateDefaults(model);
        }

        await BindDropdownsAsync(model);
        return View(FormView, model);
    }

    /// <summary>Validates and saves the requested create or edit operation.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.InsuranceTypes.View)]
    public async Task<IActionResult> SaveInsuranceType([FromForm] InsuranceTypeViewModel model, [FromForm] bool saveAndExit = true)
    {
        var id = TenantMasterOperation.ReadSaveId(Request, ModelState, nameof(model.InsuranceTypeId), model.InsuranceTypeId, model.IsEditMode);
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        var isEdit = id > 0;
        var existing = isEdit ? await LoadEligibleAsync(id!.Value) : null;
        if (isEdit && existing is null)
            return NotFound();

        model.IsEditMode = isEdit;
        NormalizePostedTemplate(model);
        model.IconClass = model.IconClass.Trim();
        if (!string.Equals(model.IconClass, existing?.IconClass?.Trim(), StringComparison.Ordinal)
            && !PolicyFormCatalog.GetIconOptions(null).Any(icon => icon.Value == model.IconClass))
            ModelState.AddModelError(nameof(model.IconClass), "Select a valid icon.");

        var companies = await dropDownBinderService.GetCompanyDropdownAsync(User.GetAgencyId());
        ValidateCompanies(model, companies);
        if (ModelState.IsValid)
        {
            if (await insuranceTypeService.FindByNameAsync(model.InsuranceType, existing?.InsuranceTypeId))
                ModelState.AddModelError(nameof(model.InsuranceType), "Insurance type is already in use.");
            await ValidateSpecializedTemplateAsync(model, existing?.InsuranceTypeId);
        }

        if (!ModelState.IsValid)
        {
            await BindDropdownsAsync(model, companies);
            return View(FormView, model);
        }

        var record = existing ?? new InsuranceTypeEntity { InsuranceType = model.InsuranceType, AgencyID = User.GetAgencyId() };
        record.InsuranceTypeCode = model.InsuranceTypeCode;
        record.IconClass = model.IconClass;
        record.AssociationWithCompanyIDs = model.AssociationWithCompanyIDs;
        record.InsuranceType = model.InsuranceType;
        record.IsActive = model.IsActive.GetValueOrDefault();
        var rowsAffected = isEdit ? await insuranceTypeService.UpdateAsync(record, User.GetAgencyId()) : await insuranceTypeService.AddAsync(record);
        TempData["RowsAffected"] = rowsAffected;
        TempData["Message"] = isEdit
            ? (rowsAffected > 0 ? Constants.SuccessMessages.MsgUpdateSuccess : Constants.ErrorMessages.MsgUpdateFailure)
            : (rowsAffected > 0 ? Constants.SuccessMessages.MsgInsertSuccess : Constants.ErrorMessages.MsgInsertFailure);

        if (saveAndExit)
            return RedirectToAction(nameof(InsuranceTypeList));

        return isEdit
            ? RedirectToAction(nameof(AddEditInsuranceType), new { id })
            : RedirectToAction(nameof(AddEditInsuranceType));
    }

    /// <summary>Soft-deletes an eligible record in the current tenant.</summary>
    [HttpDelete]
    [ValidateAntiForgeryToken]
    [RequirePermission(Permissions.InsuranceTypes.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!ModelState.IsValid || !TenantMasterOperation.IsValidDeleteId(Request, id) || await LoadEligibleAsync(id) is null)
            return NotFound();

        return await insuranceTypeService.DeleteAsync(id) > 0 ? Json(true) : Conflict();
    }

    /// <summary>Checks whether the insurance type is available for the selected operation.</summary>
    [AcceptVerbs("Get", "Post")]
    [RequirePermission(Permissions.InsuranceTypes.View)]
    public async Task<IActionResult> IsInsurancetypeExist(string InsuranceType = "")
    {
        var id = TenantMasterOperation.ReadRemoteId(Request, nameof(InsuranceTypeViewModel.InsuranceTypeId));
        if (await AuthorizeOperationAsync(id) is { } denied)
            return denied;

        if (id > 0 && await LoadEligibleAsync(id.Value) is null)
            return NotFound();

        var duplicate = await insuranceTypeService.FindByNameAsync(InsuranceType, id > 0 ? id : null);
        return duplicate ? Json("Insurance type is already in use.") : Json(true);
    }

    private Task<IActionResult?> AuthorizeOperationAsync(int? id) =>
        TenantMasterOperation.AuthorizeAsync(this, operationAuthorizer, id, Permissions.InsuranceTypes.Create, Permissions.InsuranceTypes.Edit);

    private async Task<InsuranceTypeEntity?> LoadEligibleAsync(int id, bool includeAssociations = false)
    {
        var record = await insuranceTypeService.GetByIdAsync(id, User.GetAgencyId(), includeAssociations);
        return record is { IsDeleted: false } && TenantMasterOperation.IsAgencyRow(record.AgencyID, User.GetAgencyId())
            ? record
            : null;
    }

    /// <summary>
    /// Loads company, form-template, and icon dropdowns for the master form.
    /// </summary>
    private async Task BindDropdownsAsync(InsuranceTypeViewModel model, List<DropdownItemDto>? companies = null)
    {
        companies ??= await dropDownBinderService.GetCompanyDropdownAsync(User.GetAgencyId());
        model.lstOfCompanies = DropdownMapper.ToSelectListItems(companies, model.AssociationWithCompanyIDs);
        model.FormTemplateSelectList = PolicyFormCatalog.GetTemplateOptions(model.InsuranceTypeCode)
            .Select(o => new SelectListItem { Value = o.Value, Text = o.Text, Selected = o.Selected })
            .ToList();
        model.IconSelectList = PolicyFormCatalog.GetIconOptions(model.IconClass)
            .Select(o => new SelectListItem { Value = o.Value, Text = o.Text, Selected = o.Selected })
            .ToList();
    }

    /// <summary>
    /// When a legacy row has an empty template key, pre-select the effective template
    /// so saving persists the decoupled value.
    /// </summary>
    private static void HydrateTemplateDefaults(InsuranceTypeViewModel model)
    {
        var definition = PolicyFormCatalog.ResolveDefinition(model.InsuranceTypeCode, model.InsuranceTypeId);
        model.InsuranceTypeCode = definition.Key;
        if (string.IsNullOrWhiteSpace(model.IconClass))
            model.IconClass = definition.DefaultIconClass;
    }

    private static void NormalizePostedTemplate(InsuranceTypeViewModel model)
    {
        if (PolicyFormCatalog.TryGet(model.InsuranceTypeCode, out var definition))
            model.InsuranceTypeCode = definition.Key;

        if (string.IsNullOrWhiteSpace(model.IconClass))
            model.IconClass = PolicyFormCatalog.DefaultIconClass;
    }

    /// <summary>
    /// Blocks a second active specialized form template (Motor / Health / Life / Personal Accident / Fire / Burglary / Workmen's Compensation).
    /// </summary>
    private async Task ValidateSpecializedTemplateAsync(InsuranceTypeViewModel model, int? excludeId)
    {
        if (!PolicyFormCatalog.TryGet(model.InsuranceTypeCode, out var definition))
        {
            ModelState.AddModelError(nameof(model.InsuranceTypeCode), "Select a valid form template.");
            return;
        }

        model.InsuranceTypeCode = definition.Key;

        if (!model.IsActive.GetValueOrDefault())
            return;

        var conflict = await policyFormResolver.FindConflictingActiveSpecializedAsync(definition.Key, excludeId);
        if (conflict is null)
            return;

        ModelState.AddModelError(
            nameof(model.InsuranceTypeCode),
            string.Format(
                Constants.ErrorMessages.MsgSpecializedTemplateInUse,
                definition.AdminDisplayName,
                conflict.DisplayName));
    }

    private void ValidateCompanies(InsuranceTypeViewModel model, List<DropdownItemDto> companies)
    {
        var associationField = nameof(model.AssociationWithCompanyIDs);
        if (Request.Form[associationField].Count > 1 || Request.Query.ContainsKey(associationField))
        {
            ModelState.AddModelError(associationField, "Submit one set of associated companies.");
            return;
        }

        if (string.IsNullOrEmpty(model.AssociationWithCompanyIDs))
            return;

        var allowedIds = companies.Select(company => company.Value).ToHashSet(StringComparer.Ordinal);
        var submittedIds = model.AssociationWithCompanyIDs.Split(',', StringSplitOptions.TrimEntries);
        if (submittedIds.Any(id => !allowedIds.Contains(id)))
        {
            ModelState.AddModelError(nameof(model.AssociationWithCompanyIDs), "Select valid associated companies.");
            return;
        }

        model.AssociationWithCompanyIDs = string.Join(",", submittedIds.Distinct(StringComparer.Ordinal));
    }
}
