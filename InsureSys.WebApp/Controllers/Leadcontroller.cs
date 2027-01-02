using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AutoMapper;
using Insurancesys.web.Authorization;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Controllers;

/// <summary>Agency-wide Lead listing and independently authorized Lead operations.</summary>
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = CompanyMasterConstants.TenantCompanyRoles)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class LeadController(
    ILeadService leads,
    ISubUsersService subUsers,
    PermissionOperationAuthorizer permissions,
    IDataProtectionProvider dataProtection,
    IMapper mapper,
    ILogger<LeadController> logger) : Controller
{
    private const string FormView = "../Customer/AddEditLeads";
    private const string AddRoute = "LeadAdd";
    private const string EditRoute = "LeadEdit";
    private const string ReloadMessage = "The lead changed. Reload the lead before trying again.";
    private const string InvalidIdentifier = "Invalid lead reference.";
    private static readonly string[] DisplayFields =
        ["FirstName", "LastName", "PhoneNumber", "PolicyType", "InquiryDate", "NextFollowUpDate", "LeadStatus"];

    private readonly IDataProtector _formProtector = dataProtection.CreateProtector("Leads.Form.v1");
    private readonly IDataProtector _assignmentProtector = dataProtection.CreateProtector("Leads.Assignment.v1");

    private int AgencyId => User.GetAgencyId()!.Value;
    private int ActorId => User.GetCreatorAgencyUserId()!.Value;

    /// <summary>Opens My Leads.</summary>
    [HttpGet("Leads")]
    [RequirePermission(Permissions.Leads.View)]
    public IActionResult ListOfLeads() => View("../Customer/ListOfLeads");

    /// <summary>Returns the bounded, projected Lead grid page.</summary>
    [HttpPost]
    [RequirePermission(Permissions.Leads.View)]
    public async Task<IActionResult> GetData()
    {
        if (!Request.HasFormContentType)
            return BadRequest();

        var form = Request.Form;
        var convertedMode = DataTableHelper.SearchSortValue(form, "leadListMode") == "1";
        var showActions = !convertedMode && (await CanAsync(Permissions.Leads.Edit)
            || await CanAsync(Permissions.Leads.Delete) || await CanAsync(Permissions.Leads.Assign)
            || await CanAsync(Permissions.Leads.Convert));

        var result = await DataTableHelper.BuildGridResponseAsync(Request, leads.GetAllAsync, _ =>
        {
            var field = DataTableHelper.SearchSortValue(form, "SortingField") switch
            {
                "FirstName" => "Lead.FirstName",
                "LastName" => "Lead.LastName",
                "InquiryDate" => "Lead.InquiryDate",
                "NextFollowUpDate" => "Lead.NextFollowUpDate",
                _ => "Lead.LeadID"
            };
            var direction = string.Equals(DataTableHelper.SearchSortValue(form, "sSortDir_0"), "asc",
                StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
            var search = DataTableHelper.SearchSortValue(form, "searchText");
            return new Dictionary<string, object>
            {
                ["@SortExp"] = field == "Lead.LeadID" ? $"{field} {direction}" : $"{field} {direction},Lead.LeadID",
                ["@SearchTerm"] = search[..Math.Min(search.Length, 50)],
                ["@PageNumber"] = Math.Max(0, ReadGridInt("iDisplayStart", 0)),
                ["@PageSize"] = Math.Clamp(ReadGridInt("iDisplayLength", 10), 1, 200),
                ["@LeadListMode"] = convertedMode ? "1" : "0"
            };
        });

        var rows = result.data;
        var mutableIds = new HashSet<int>();
        if (showActions && rows.Count > 0)
        {
            var ids = rows.Where(row => ReadCell(row, "ConvertedCustomerID") is "NA")
                .Select(ReadRowId).Where(id => id > 0).Distinct().ToArray();
            if (ids.Length > 0)
                mutableIds = await leads.GetMutableIdsAsync(ids, AgencyId);
        }

        result.data = rows.Select(row =>
        {
            var projected = DisplayFields.ToDictionary(field => field, field => ReadCell(row, field) ?? "NA");
            var id = ReadRowId(row);
            if (mutableIds.Contains(id))
            {
                projected["LeadID"] = id;
                projected["IsConverted"] = false;
            }
            return projected;
        }).ToList();
        return Json(result);

        int ReadGridInt(string key, int fallback) =>
            int.TryParse(DataTableHelper.SearchSortValue(form, key), out var value) ? value : fallback;
    }

    /// <summary>Opens the Add or Edit form using the matched route and its validated identifier.</summary>
    [HttpGet("Leads/Add", Name = AddRoute)]
    [HttpGet("Leads/Edit/{id}", Name = EditRoute)]
    [RequirePermission(Permissions.Leads.View)]
    public async Task<IActionResult> AddEditLeads()
    {
        var leadId = TenantMasterOperation.ReadFormRouteId(Request, nameof(LeadViewModel.LeadID));
        var denial = await AuthorizeFormAsync(leadId);
        if (denial != null)
            return denial;

        var model = new LeadViewModel();
        int? originalAssignee = null;
        if (leadId > 0)
        {
            var lead = await leads.GetByIdAsync(leadId.Value, AgencyId);
            if (lead == null)
                return NotFound();
            model = mapper.Map<LeadViewModel>(lead);
            model.IsEditMode = true;
            originalAssignee = lead.AssignedTo;
        }

        var canAssign = await CanAsync(Permissions.Leads.Assign);
        if (!canAssign)
            model.AssignedTo = null;
        model.FormTicket = Protect(_formProtector, model.LeadID, canAssign ? originalAssignee : null, canAssign);
        await BindListsAsync(model, canAssign);
        return View(FormView, model);
    }

    /// <summary>Validates the original form intent and saves only the fields in that operation.</summary>
    [HttpPost]
    [RequirePermission(Permissions.Leads.View)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLead([FromForm] LeadViewModel model, [FromForm] bool saveAndExit = true)
    {
        var id = TenantMasterOperation.ReadSaveId(Request, ModelState, nameof(model.LeadID), model.LeadID, model.IsEditMode);
        // Reject an invalid identifier before it can select a persistence operation.
        if (id == null || Request.Form[nameof(model.FormTicket)].Count != 1
            || ReadTicket(_formProtector, model.FormTicket, id.Value) is not LeadFormTicket ticket)
            return BadRequest(InvalidIdentifier);

        var denial = await AuthorizeFormAsync(id);
        if (denial != null)
            return denial;

        var isEdit = id > 0;
        model.IsEditMode = isEdit;
        LeadEntity? current = null;
        if (isEdit)
        {
            current = await leads.GetByIdAsync(id.Value, AgencyId);
            if (current == null)
                return NotFound();
        }

        var canAssign = await CanAsync(Permissions.Leads.Assign);
        var originalAssignee = ticket.CanAssign ? ticket.OriginalAssignee : current?.AssignedTo;
        var newAssignee = model.AssignedTo.HasValue && model.AssignedTo != originalAssignee
            ? model.AssignedTo : null;
        if (Request.Form[nameof(model.AssignedTo)].Count > 1)
            return BadRequest(Constants.SubUserMapping.SelectFromAgency);
        if (newAssignee.HasValue && !canAssign)
        {
            var decision = await permissions.AuthorizeAsync(Permissions.Leads.Assign, HttpContext.RequestAborted);
            return await DenyAsync(decision);
        }

        if (newAssignee.HasValue && !ticket.CanAssign)
            return Conflict(ReloadMessage);

        await BindListsAsync(model, canAssign && newAssignee.HasValue);
        ValidateReference(model.PolicyTypeID, model.lstInsuranceType, nameof(model.PolicyTypeID), required: true);
        ValidateReference(model.CompanyID, model.lstCompanies, nameof(model.CompanyID));
        ValidateReference(model.LeadStatus, model.lstLeadStatus, nameof(model.LeadStatus));
        if (newAssignee.HasValue)
            ValidateReference(newAssignee.Value.ToString(CultureInfo.InvariantCulture), model.SubUserSelectList!,
                nameof(model.AssignedTo));

        if (!ModelState.IsValid)
        {
            if (canAssign && model.SubUserSelectList == null)
                await BindAssigneesAsync(model);
            return View(FormView, model);
        }

        var lead = new LeadEntity
        {
            LeadID = id.Value,
            FirstName = model.FirstName,
            LastName = model.LastName,
            PhoneNumber = model.PhoneNumber,
            PolicyTypeID = int.Parse(model.PolicyTypeID, CultureInfo.InvariantCulture),
            CompanyID = ParseOptionalId(model.CompanyID),
            Email = model.Email,
            LeadStatus = string.IsNullOrEmpty(model.LeadStatus) ? null : short.Parse(model.LeadStatus, CultureInfo.InvariantCulture),
            LeadSource = model.LeadSource,
            NextFollowUpDate = model.NextFollowUpDate,
            Address = model.Address,
            Notes = model.Notes,
            AgencyID = AgencyId
        };
        int affected;
        if (isEdit)
        {
            affected = await leads.UpdateAsync(lead, AgencyId, originalAssignee, newAssignee);
            if (affected != 1)
                return Conflict(ReloadMessage);
        }
        else
        {
            lead.IsActive = true;
            lead.IsDeleted = false;
            lead.CreatedByUserId = ActorId;
            lead.AssignedTo = newAssignee ?? ActorId;
            affected = await leads.AddAsync(lead);
        }

        TempData["RowsAffected"] = affected;
        TempData["Message"] = isEdit ? Constants.SuccessMessages.MsgUpdateSuccess
            : affected == 1 ? Constants.SuccessMessages.MsgInsertSuccess : Constants.ErrorMessages.MsgInsertFailure;
        if (saveAndExit)
            return RedirectToAction(nameof(ListOfLeads));

        return isEdit ? RedirectToRoute(EditRoute, new { id }) : RedirectToRoute(AddRoute);
    }

    /// <summary>Returns the selectable companies for a permitted Lead form.</summary>
    [HttpPost]
    [RequirePermission(Permissions.Leads.View)]
    public async Task<IActionResult> GetCompaniesByPolicyType([FromForm] int insuranceTypeId)
    {
        var decision = await permissions.AuthorizeAsync(Permissions.Leads.Create, HttpContext.RequestAborted);
        if (!decision.IsAllowed)
            decision = await permissions.AuthorizeAsync(Permissions.Leads.Edit, HttpContext.RequestAborted);
        if (!decision.IsAllowed)
            return await DenyAsync(decision);

        if (!ModelState.IsValid || !IsSingleFormId(nameof(insuranceTypeId), insuranceTypeId))
            return BadRequest();
        var options = await leads.GetCompaniesAsync(insuranceTypeId, AgencyId);
        return Json(options.Select(item => new { value = item.Value, text = item.Text }));
    }

    /// <summary>Deletes an eligible Lead without removing customer history.</summary>
    [HttpDelete]
    [RequirePermission(Permissions.Leads.Delete)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TenantMasterOperation.IsValidDeleteId(Request, id))
            return BadRequest();
        return await leads.DeleteAsync(id, AgencyId) == 1 ? Json(true) : NotFound();
    }

    /// <summary>Returns assignment choices and the concurrency ticket for one eligible Lead.</summary>
    [HttpGet]
    [RequirePermission(Permissions.Leads.Assign)]
    public async Task<IActionResult> AssignmentOptions([FromQuery] int leadId)
    {
        if (!ModelState.IsValid || leadId <= 0 || Request.Query[nameof(leadId)].Count != 1
            || Request.RouteValues.ContainsKey("id") || Request.Query.ContainsKey("id"))
            return BadRequest();
        var lead = await leads.GetByIdAsync(leadId, AgencyId);
        if (lead == null)
            return NotFound();

        var options = await subUsers.GetActiveSubUsersAsync(AgencyId);
        return Json(new
        {
            assignmentTicket = Protect(_assignmentProtector, leadId, lead.AssignedTo, canAssign: true),
            options = options.Select(option => new
            {
                value = option.UserId,
                text = option.DisplayName,
                selected = option.UserId == lead.AssignedTo
            })
        });
    }

    /// <summary>Changes only AssignedTo when the original assignment still matches.</summary>
    [HttpPost]
    [RequirePermission(Permissions.Leads.Assign)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign([FromForm] int leadId, [FromForm] int assignedTo, [FromForm] string assignmentTicket)
    {
        if (!ModelState.IsValid || !IsSingleFormId(nameof(leadId), leadId) || !IsSingleFormId(nameof(assignedTo), assignedTo)
            || Request.Form[nameof(assignmentTicket)].Count != 1
            || ReadTicket(_assignmentProtector, assignmentTicket, leadId) is not LeadFormTicket ticket)
            return BadRequest(InvalidIdentifier);

        var current = await leads.GetByIdAsync(leadId, AgencyId);
        if (current == null)
            return NotFound();
        if (assignedTo == ticket.OriginalAssignee && assignedTo == current.AssignedTo)
            return Json(new { changed = false });
        if (ticket.OriginalAssignee != current.AssignedTo)
            return Conflict(ReloadMessage);

        var options = await subUsers.GetActiveSubUsersAsync(AgencyId);
        if (!options.Any(option => option.UserId == assignedTo))
            return BadRequest(Constants.SubUserMapping.SelectFromAgency);

        return await leads.AssignAsync(leadId, AgencyId, ticket.OriginalAssignee, assignedTo) == 1
            ? Json(new { changed = true }) : Conflict(ReloadMessage);
    }

    /// <summary>Converts one Lead from stored data in a tenant transaction.</summary>
    [HttpPost]
    [RequirePermission(Permissions.Leads.Convert)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConvertToCustomer([FromForm] int leadId)
    {
        if (!ModelState.IsValid || !IsSingleFormId(nameof(leadId), leadId))
            return BadRequest(InvalidIdentifier);

        try
        {
            // Customer/Edit is restricted to SuperAdmin and AgencyAdmin. Only the verified
            // tenant AgencyAdmin can satisfy both that boundary and this Lead operation.
            var result = await leads.ConvertAsync(leadId, AgencyId, ActorId, User.IsInRole(nameof(Roles.AgencyAdmin)));
            if (result.Outcome == LeadConversionOutcome.LeadNotFound)
                return NotFound(new { message = Constants.LeadConversion.LeadNotFound });

            var success = result.Outcome == LeadConversionOutcome.Converted;
            var message = success ? Constants.LeadConversion.Converted : Constants.LeadConversion.AlreadyCustomer;
            if (!string.IsNullOrWhiteSpace(result.CustomerToken))
            {
                var customerUrl = Url.Content("~/Customer/Edit/" + Uri.EscapeDataString(result.CustomerToken));
                return Json(new { success, alreadyConverted = !success, message, customerUrl });
            }
            return Json(new { success, alreadyConverted = !success, message });
        }
        catch (Exception)
        {
            logger.LogError("Lead conversion failed for lead {LeadId}. Request {RequestId}.", leadId, HttpContext.TraceIdentifier);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = Constants.LeadConversion.Failed });
        }
    }

    private Task<IActionResult?> AuthorizeFormAsync(int? id) => TenantMasterOperation.AuthorizeAsync(
        this, permissions, id, Permissions.Leads.Create, Permissions.Leads.Edit);

    private async Task<bool> CanAsync(string code) =>
        (await permissions.AuthorizeAsync(code, HttpContext.RequestAborted)).IsAllowed;

    private async Task<IActionResult> DenyAsync(PermissionDecision decision)
    {
        HttpContext.Items[PermissionAuthorizationConstants.DecisionItemKey] = decision;
        if (PermissionRequestClassifier.PrefersMachineReadableResponse(HttpContext))
        {
            await PermissionAuthorizationResponseWriter.WriteFailureAsync(HttpContext, decision);
            return new EmptyResult();
        }

        return decision.Outcome == PermissionDecisionOutcome.Unavailable
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, PermissionAuthorizationMessages.Unavailable)
            : Forbid(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private async Task BindListsAsync(LeadViewModel model, bool canAssign)
    {
        model.lstInsuranceType = DropdownMapper.ToSelectListItems(await leads.GetPolicyTypesAsync(AgencyId));
        model.lstLeadStatus = DropdownMapper.ToSelectListItems(await leads.GetStatusesAsync(AgencyId));
        model.lstCompanies = ParseOptionalId(model.PolicyTypeID) is int typeId
            ? DropdownMapper.ToSelectListItems(await leads.GetCompaniesAsync(typeId, AgencyId)) : [];
        model.SubUserSelectList = null;
        if (canAssign)
            await BindAssigneesAsync(model);
    }

    private async Task BindAssigneesAsync(LeadViewModel model)
    {
        var options = await subUsers.GetActiveSubUsersAsync(AgencyId);
        model.SubUserSelectList = options.Select(option => new SelectListItem(
            option.DisplayName, option.UserId.ToString(CultureInfo.InvariantCulture),
            option.UserId == model.AssignedTo)).ToList();
    }

    private void ValidateReference(string? value, List<SelectListItem> options, string field, bool required = false)
    {
        if ((required || !string.IsNullOrEmpty(value)) && !options.Any(option => option.Value == value))
            ModelState.AddModelError(field, "Select an available option.");
    }

    private bool IsSingleFormId(string name, int value) =>
        value > 0 && Request.HasFormContentType && Request.Form[name].Count == 1
        && !Request.Form.ContainsKey("id") && !Request.Query.ContainsKey(name)
        && !Request.Query.ContainsKey("id") && !Request.RouteValues.ContainsKey("id");

    private string Protect(IDataProtector protector, int id, int? originalAssignee, bool canAssign) =>
        protector.Protect(JsonSerializer.Serialize(new LeadFormTicket(id, AgencyId, ActorId, originalAssignee, canAssign)));

    private LeadFormTicket? ReadTicket(IDataProtector protector, string? token, int id)
    {
        if (string.IsNullOrEmpty(token))
            return null;
        try
        {
            var ticket = JsonSerializer.Deserialize<LeadFormTicket>(protector.Unprotect(token));
            return ticket?.Id == id && ticket.AgencyId == AgencyId && ticket.ActorId == ActorId ? ticket : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static int? ParseOptionalId(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;

    private static int ReadRowId(Dictionary<string, object> row) =>
        int.TryParse(Convert.ToString(ReadCell(row, "LeadID"), CultureInfo.InvariantCulture), out var id) ? id : 0;

    private static object? ReadCell(Dictionary<string, object> row, string field) =>
        row.FirstOrDefault(cell => string.Equals(cell.Key, field, StringComparison.OrdinalIgnoreCase)).Value;

    private sealed record LeadFormTicket(int Id, int AgencyId, int ActorId, int? OriginalAssignee, bool CanAssign);
}
