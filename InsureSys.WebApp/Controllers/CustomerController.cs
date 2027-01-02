using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AutoMapper;
using Insurancesys.web.Authorization;
using Insurancesys.web.CustomerImport;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using Insurancesys.web.PolicyForms;
using Insurancesys.web.Utility;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PolicyForms;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using InsuranceSys.Domain.PolicyForms;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Controllers
{
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = CompanyMasterConstants.TenantCompanyRoles)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class CustomerController(
        IMapper mapper,
        ICustomerService customerService,
        IDropDownBinderService dropDownBinderService,
        IInsuranceTypeService insuranceTypeService,
        IPolicyFormResolver policyFormResolver,
        IPolicyFormRegistry policyFormRegistry,
        ISubUsersService subUsersService,
        ICountryService countryService,
        IStateService stateService,
        PermissionOperationAuthorizer permissions,
        IDataProtectionProvider dataProtection,
        ILogger<CustomerController> logger) : Controller
    {
        #region Fields & Constants

        private const string InvalidReferenceMessage = "Invalid customer reference.";
        private const string ReloadMessage = "The customer changed. Reload the customer before trying again.";
        private const string NotFoundMessage = "Customer not found.";
        private const string SubmitCustomerOnly = "customeronly";
        private const string SubmitCustomerWithPolicies = "customerwithpolicies";

        private static readonly string[] ContactFieldNames =
        [
            nameof(CustomerViewModel.Phone),
            nameof(CustomerViewModel.Email),
            nameof(CustomerViewModel.AddressLine1),
            nameof(CustomerViewModel.AddressLine2),
            nameof(CustomerViewModel.City),
            nameof(CustomerViewModel.ZipCode),
            nameof(CustomerViewModel.CountryID),
            nameof(CustomerViewModel.StateID),
            nameof(CustomerViewModel.Country),
            nameof(CustomerViewModel.State)
        ];

        private static readonly string[] ReminderFieldNames =
        [
            nameof(CustomerViewModel.SmsReminderEnabled),
            nameof(CustomerViewModel.EmailReminderEnabled),
            nameof(CustomerViewModel.WhatsAppReminderEnabled)
        ];

        private readonly IMapper _mapper = mapper;
        private readonly ICustomerService _customerService = customerService;
        private readonly IDropDownBinderService _dropDownBinderService = dropDownBinderService;
        private readonly IInsuranceTypeService _insuranceTypeService = insuranceTypeService;
        private readonly IPolicyFormResolver _policyFormResolver = policyFormResolver;
        private readonly IPolicyFormRegistry _policyFormRegistry = policyFormRegistry;
        private readonly ISubUsersService _subUsersService = subUsersService;
        private readonly ICountryService _countryService = countryService;
        private readonly IStateService _stateService = stateService;
        private readonly PermissionOperationAuthorizer _permissions = permissions;
        private readonly IDataProtector _formProtector = dataProtection.CreateProtector("Customers.Form.v1");
        private readonly IDataProtector _assignmentProtector = dataProtection.CreateProtector("Customers.Assignment.v1");
        private readonly ILogger<CustomerController> _logger = logger;

        private int AgencyId => User.GetAgencyId()!.Value;
        private int ActorId => User.GetCreatorAgencyUserId()!.Value;

        #endregion

        #region Public API Endpoints

        [HttpGet("Customers")]
        [RequirePermission(Permissions.Customers.View)]
        public IActionResult ListOfCustomers()
        {
            return View("../Customer/ListOfCustomers");
        }

        [HttpPost]
        [RequirePermission(Permissions.Customers.View)]
        public async Task<IActionResult> GetData()
        {
            if (!Request.HasFormContentType)
                return BadRequest();

            var canContact = await CanAsync(Permissions.Customers.ViewContactDetails);
            var canPolicyCount = IsAgencyAdmin() && await CanAsync(Permissions.Policies.View);
            var canRowToken = canPolicyCount
                || canContact
                || await CanAsync(Permissions.Customers.Edit)
                || await CanAsync(Permissions.Customers.Delete)
                || await CanAsync(Permissions.Customers.Assign)
                || await CanAsync(Permissions.Customers.UpdateStatus);

            var form = Request.Form;
            var statusFilter = NormalizeCustomerStatusFilter(DataTableHelper.SearchSortValue(form, "statusFilter"));
            var search = DataTableHelper.SearchSortValue(form, "searchText");
            if (search.Length > 100)
                search = search[..100];

            var sortField = ResolveAllowedSortField(
                DataTableHelper.SearchSortValue(form, "SortingField"),
                canContact,
                canPolicyCount);
            var sortDir = string.Equals(DataTableHelper.SearchSortValue(form, "sSortDir_0"), "asc", StringComparison.OrdinalIgnoreCase)
                ? "ASC"
                : "DESC";
            var pageStart = int.TryParse(DataTableHelper.SearchSortValue(form, "iDisplayStart"), out var start) ? Math.Max(0, start) : 0;
            var pageSize = int.TryParse(DataTableHelper.SearchSortValue(form, "iDisplayLength"), out var length) ? Math.Clamp(length, 1, 200) : 10;

            Models.Common.DataTableResponse result;
            try
            {
                result = await DataTableHelper.BuildGridResponseAsync(
                    Request,
                    _customerService.GetAllAsync,
                    _ => new Dictionary<string, object>
                    {
                        ["@PageNumber"] = pageStart,
                        ["@PageSize"] = pageSize,
                        ["@SearchTerm"] = search,
                        ["@SortExp"] = $"{sortField} {sortDir}",
                        ["@StatusFilter"] = statusFilter,
                        ["@IncludeContactDetails"] = canContact ? 1 : 0,
                        ["@IncludePolicyCount"] = canPolicyCount ? 1 : 0
                    });
            }
            catch (TenantSchemaMismatchException ex)
            {
                _logger.LogError(
                    "Tenant schema mismatch in {ProcedureName} for agency {AgencyId}. Request {RequestId}.",
                    ex.ProcedureName,
                    AgencyId,
                    HttpContext.TraceIdentifier);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    outcome = "unavailable",
                    message = "Customer listing is temporarily unavailable while database updates are pending."
                });
            }

            result.data = result.data.Select(row =>
            {
                var projected = new Dictionary<string, object>
                {
                    ["FirstName"] = ReadCell(row, "FirstName") ?? "NA",
                    ["LastName"] = ReadCell(row, "LastName") ?? "NA",
                    ["DOB"] = ReadCell(row, "DOB") ?? "NA",
                    ["IsActive"] = ReadCell(row, "IsActive") ?? false
                };

                if (canContact)
                {
                    projected["Email"] = ReadCell(row, "Email") ?? "NA";
                    projected["Phone"] = ReadCell(row, "Phone") ?? "NA";
                }

                if (canPolicyCount)
                    projected["PolicyCount"] = ReadCell(row, "PolicyCount") ?? 0;

                if (canRowToken)
                {
                    var token = ReadCell(row, "EncryptedCustomerId");
                    if (token is string tokenStr && !string.IsNullOrWhiteSpace(tokenStr) && !string.Equals(tokenStr, "NA", StringComparison.Ordinal))
                        projected["EncryptedCustomerId"] = tokenStr;
                }

                return projected;
            }).ToList();

            return Json(result);
        }

        /// <summary>
        /// Soft-deletes a customer. <paramref name="id"/> is the encrypted token (same as <c>EncryptedCustomerId</c>).
        /// </summary>
        [HttpDelete]
        [RequirePermission(Permissions.Customers.Delete)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (!TryReadSingleEncryptedId(id, out var customerId))
                return BadRequest(InvalidReferenceMessage);

            var rows = await _customerService.DeleteAsync(customerId, AgencyId);
            return rows > 0 ? new JsonResult(true) : NotFound(false);
        }

        /// <summary>
        /// Activates or deactivates a customer independently of Customers.Edit.
        /// </summary>
        [HttpPost]
        [RequirePermission(Permissions.Customers.UpdateStatus)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(string id, bool status)
        {
            if (!Request.HasFormContentType
                || Request.Form["status"].Count != 1
                || !bool.TryParse(Request.Form["status"][0], out var parsedStatus)
                || parsedStatus != status
                || !TryReadSingleEncryptedId(id, out var customerId))
            {
                return BadRequest(new { success = false, message = InvalidReferenceMessage });
            }

            var rows = await _customerService.UpdateStatusAsync(customerId, parsedStatus, AgencyId);
            if (rows <= 0)
                return NotFound(new { success = false, message = "Customer not found or already removed." });

            return Json(new { success = true, message = Constants.ScriptMessages.MsgStatusChangeSuccess });
        }

        /// <summary>
        /// On-demand read-only contact details for authorized callers. Never called per grid row.
        /// </summary>
        [HttpGet]
        [RequirePermission(Permissions.Customers.ViewContactDetails)]
        public async Task<IActionResult> ContactDetails([FromQuery] string id)
        {
            if (!TryReadSingleEncryptedId(id, out var customerId))
                return BadRequest(new { message = InvalidReferenceMessage });

            var entity = await _customerService.GetCustomerByIdAsync(customerId, AgencyId);
            if (entity == null)
                return NotFound(new { message = NotFoundMessage });

            var (countryName, stateName) = await ResolveLocationDisplayNamesAsync(entity.Country, entity.State);
            return Json(new
            {
                phone = entity.Phone,
                email = entity.Email,
                addressLine1 = entity.AddressLine1,
                addressLine2 = entity.AddressLine2,
                city = entity.City,
                zipCode = entity.ZipCode,
                countryName,
                stateName
            });
        }

        /// <summary>
        /// Returns active agency sub-user options and a concurrency ticket for one customer.
        /// </summary>
        [HttpGet]
        [RequirePermission(Permissions.Customers.Assign)]
        public async Task<IActionResult> AssignmentOptions([FromQuery] string id)
        {
            if (!TryReadSingleEncryptedId(id, out var customerId))
                return BadRequest(new { message = InvalidReferenceMessage });

            var customer = await _customerService.GetCustomerByIdAsync(customerId, AgencyId);
            if (customer == null)
                return NotFound(new { message = NotFoundMessage });

            var options = await _subUsersService.GetActiveSubUsersAsync(AgencyId, customer.AssignedTo);
            return Json(new
            {
                assignmentTicket = Protect(_assignmentProtector, new CustomerAssignmentTicket(customerId, AgencyId, ActorId, customer.AssignedTo)),
                options = options.Select(option => new
                {
                    value = option.UserId,
                    text = option.DisplayName,
                    selected = option.UserId == customer.AssignedTo
                })
            });
        }

        /// <summary>
        /// Changes only AssignedTo when the stored nullable assignment still matches the ticket.
        /// </summary>
        [HttpPost]
        [RequirePermission(Permissions.Customers.Assign)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign([FromForm] string id, [FromForm] int assignedTo, [FromForm] string assignmentTicket)
        {
            if (!Request.HasFormContentType
                || Request.Form["id"].Count != 1
                || Request.Form["assignedTo"].Count != 1
                || Request.Form["assignmentTicket"].Count != 1
                || assignedTo <= 0
                || !TryResolveCustomerId(id, out var customerId)
                || ReadAssignmentTicket(assignmentTicket, customerId) is not CustomerAssignmentTicket ticket)
            {
                return BadRequest(new { message = InvalidReferenceMessage });
            }

            var current = await _customerService.GetCustomerByIdAsync(customerId, AgencyId);
            if (current == null)
                return NotFound(new { message = NotFoundMessage });

            if (assignedTo == ticket.OriginalAssignee && assignedTo == current.AssignedTo)
                return Json(new { changed = false });

            if (ticket.OriginalAssignee != current.AssignedTo)
                return Conflict(new { message = ReloadMessage });

            var options = await _subUsersService.GetActiveSubUsersAsync(AgencyId);
            if (!options.Any(option => option.UserId == assignedTo))
                return BadRequest(new { message = Constants.SubUserMapping.SelectFromAgency });

            var rows = await _customerService.AssignCustomerAsync(customerId, AgencyId, ticket.OriginalAssignee, assignedTo);
            return rows == 1 ? Json(new { changed = true }) : Conflict(new { message = ReloadMessage });
        }

        [HttpGet("Customer/Add")]
        [HttpGet("Customer/Edit/{id}")]
        [RequirePermission(Permissions.Customers.View)]
        public async Task<IActionResult> AddEditCustomer(string? id = null)
        {
            var customerId = ReadEncryptedFormRouteId(Request);
            if (customerId == null)
            {
                TempData["Message"] = InvalidReferenceMessage;
                TempData["RowsAffected"] = "0";
                return RedirectToAction(nameof(ListOfCustomers));
            }

            var denial = await AuthorizeFormAsync(customerId);
            if (denial != null)
                return denial;

            var canAssign = await CanAsync(Permissions.Customers.Assign);
            var canManagePrefs = await CanAsync(Permissions.Policies.ManageRenewalPreferences);
            var isAdmin = IsAgencyAdmin();

            if (customerId == 0)
            {
                var newModel = new CustomerViewModel
                {
                    IsEditMode = false,
                    IsActive = true,
                    StoredIsActive = true,
                    CanViewContactDetails = true,
                    CanEditContactDetails = true,
                    CanAssign = canAssign,
                    CanManageRenewalPreferences = canManagePrefs,
                    CanManagePolicies = isAdmin,
                    CanManageDocuments = isAdmin
                };
                newModel.FormTicket = Protect(_formProtector, new CustomerFormTicket(
                    0, AgencyId, ActorId, null, canAssign, true, true, canManagePrefs));
                await PopulateFormDropdownsAsync(newModel, canEditContacts: true, canAssign, originalAssignee: null);
                return View("../Customer/AddEditCustomer", newModel);
            }

            var entity = await _customerService.GetCustomerByIdAsync(customerId.Value, AgencyId);
            if (entity == null)
            {
                TempData["Message"] = NotFoundMessage;
                TempData["RowsAffected"] = "0";
                return RedirectToAction(nameof(ListOfCustomers));
            }

            var canViewContact = await CanAsync(Permissions.Customers.ViewContactDetails);
            var canEditContact = canViewContact && await CanAsync(Permissions.Customers.EditContactDetails);

            var model = new CustomerViewModel
            {
                CustomerID = entity.CustomerID,
                IsEditMode = true,
                IsActive = entity.IsActive,
                StoredIsActive = entity.IsActive,
                FirstName = entity.FirstName,
                LastName = entity.LastName,
                DOB = entity.DOB,
                AnniversaryDate = entity.AnniversaryDate,
                Gender = entity.Gender,
                SmsReminderEnabled = entity.SmsReminderEnabled,
                EmailReminderEnabled = entity.EmailReminderEnabled,
                WhatsAppReminderEnabled = entity.WhatsAppReminderEnabled,
                AssignedTo = canAssign ? entity.AssignedTo : null,
                CanViewContactDetails = canViewContact,
                CanEditContactDetails = canEditContact,
                CanAssign = canAssign,
                CanManageRenewalPreferences = canManagePrefs,
                CanManagePolicies = isAdmin,
                CanManageDocuments = isAdmin
            };

            if (canViewContact)
            {
                model.Phone = entity.Phone;
                model.Email = entity.Email;
                model.AddressLine1 = entity.AddressLine1;
                model.AddressLine2 = entity.AddressLine2;
                model.City = entity.City;
                model.ZipCode = entity.ZipCode;
                model.Country = entity.Country;
                model.State = entity.State;
                if (int.TryParse(entity.Country, NumberStyles.None, CultureInfo.InvariantCulture, out var cid) && cid > 0)
                    model.CountryID = cid;
                if (int.TryParse(entity.State, NumberStyles.None, CultureInfo.InvariantCulture, out var sid) && sid > 0)
                    model.StateID = sid;
                if (!canEditContact)
                {
                    var (countryName, stateName) = await ResolveLocationDisplayNamesAsync(entity.Country, entity.State);
                    model.CountryDisplayName = countryName;
                    model.StateDisplayName = stateName;
                }
            }

            model.FormTicket = Protect(_formProtector, new CustomerFormTicket(
                entity.CustomerID, AgencyId, ActorId, entity.AssignedTo, canAssign, canViewContact, canEditContact, canManagePrefs));
            await PopulateFormDropdownsAsync(model, canEditContact, canAssign, entity.AssignedTo);
            return View("../Customer/AddEditCustomer", model);
        }

        [HttpPost]
        [RequirePermission(Permissions.Customers.View)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCustomer(CustomerViewModel model)
        {
            var id = TenantMasterOperation.ReadSaveId(Request, ModelState, nameof(model.CustomerID), model.CustomerID, model.IsEditMode);
            if (id == null
                || Request.Form[nameof(model.FormTicket)].Count != 1
                || ReadFormTicket(model.FormTicket, id.Value) is not CustomerFormTicket ticket)
            {
                return SaveRejected(StatusCodes.Status400BadRequest, InvalidReferenceMessage);
            }

            var denial = await AuthorizeFormAsync(id);
            if (denial != null)
                return denial;

            var isEdit = id.Value > 0;
            model.IsEditMode = isEdit;
            var isAdmin = IsAgencyAdmin();

            if (string.Equals(model.SubmitType, SubmitCustomerWithPolicies, StringComparison.OrdinalIgnoreCase) && !isAdmin)
                return await DenyAsync(PermissionDecision.Deny(Permissions.Policies.View, "Policy management is restricted."));

            CustomerEntity? existing = null;
            if (isEdit)
            {
                existing = await _customerService.GetCustomerByIdAsync(id.Value, AgencyId);
                if (existing == null)
                    return SaveRejected(StatusCodes.Status404NotFound, NotFoundMessage);
            }

            var canViewContact = !isEdit || await CanAsync(Permissions.Customers.ViewContactDetails);
            var canEditContact = !isEdit || (canViewContact && await CanAsync(Permissions.Customers.EditContactDetails));
            var canAssign = await CanAsync(Permissions.Customers.Assign);
            var canManagePrefs = await CanAsync(Permissions.Policies.ManageRenewalPreferences);

            // Reject unexpected contact submissions on Edit when contact editing is not permitted.
            if (isEdit && !canEditContact && HasAnyFormKey(ContactFieldNames))
                return await DenyAsync(PermissionDecision.Deny(Permissions.Customers.EditContactDetails, "Contact editing is not permitted."));

            // Reject unexpected reminder preference submissions when preference management is not permitted.
            if (!canManagePrefs && HasAnyFormKey(ReminderFieldNames))
                return await DenyAsync(PermissionDecision.Deny(Permissions.Policies.ManageRenewalPreferences, "Reminder preference changes are not permitted."));

            if (!canEditContact)
            {
                foreach (var key in ContactFieldNames)
                    ModelState.Remove(key);
            }

            if (Request.Form[nameof(model.AssignedTo)].Count > 1)
                return SaveRejected(StatusCodes.Status400BadRequest, Constants.SubUserMapping.SelectFromAgency);

            var postedAssignee = model.AssignedTo is > 0 ? model.AssignedTo : null;
            if (postedAssignee.HasValue && !canAssign)
                return await DenyAsync(PermissionDecision.Deny(Permissions.Customers.Assign, "Customer assignment is not permitted."));

            var originalAssignee = ticket.CanAssign ? ticket.OriginalAssignee : existing?.AssignedTo;
            var hasAssignmentChange = canAssign && postedAssignee.HasValue && postedAssignee != originalAssignee;
            if (hasAssignmentChange && !ticket.CanAssign)
                return SaveRejected(StatusCodes.Status409Conflict, ReloadMessage);

            if (canAssign && postedAssignee.HasValue)
            {
                var allowed = await _subUsersService.GetActiveSubUsersAsync(AgencyId, isEdit ? originalAssignee : null);
                if (!allowed.Any(option => option.UserId == postedAssignee.Value))
                    ModelState.AddModelError(nameof(model.AssignedTo), Constants.SubUserMapping.SelectFromAgency);
            }

            if (canEditContact)
                await ValidateLocationReferencesAsync(model);

            if (!ModelState.IsValid)
            {
                const string invalidMessage = "Please correct the errors and try again.";
                if (WantsJsonSave())
                    return Json(new { success = false, message = invalidMessage });

                HydrateRedisplayModel(model, existing, canViewContact, canEditContact, canAssign, canManagePrefs, isAdmin);
                if (isEdit && canViewContact && !canEditContact && existing != null)
                {
                    var (countryName, stateName) = await ResolveLocationDisplayNamesAsync(existing.Country, existing.State);
                    model.CountryDisplayName = countryName;
                    model.StateDisplayName = stateName;
                }

                await PopulateFormDropdownsAsync(model, canEditContact, canAssign, originalAssignee);
                TempData["Message"] = invalidMessage;
                TempData["RowsAffected"] = "0";
                return View("AddEditCustomer", model);
            }

            if (canEditContact)
                await HydrateLocationNamesFromIdsAsync(model);

            int savedCustomerId;
            string? encryptedToken;
            if (isEdit)
            {
                var updateRequest = new CustomerUpdateRequest
                {
                    CustomerId = id.Value,
                    AgencyId = AgencyId,
                    FirstName = model.FirstName.Trim(),
                    LastName = string.IsNullOrWhiteSpace(model.LastName) ? null : model.LastName.Trim(),
                    DOB = model.DOB,
                    AnniversaryDate = model.AnniversaryDate,
                    Gender = model.Gender,
                    UpdateContacts = canEditContact,
                    Phone = model.Phone,
                    Email = model.Email,
                    AddressLine1 = model.AddressLine1,
                    AddressLine2 = model.AddressLine2,
                    Country = model.Country,
                    State = model.State,
                    City = model.City,
                    ZipCode = model.ZipCode,
                    UpdateReminderPreferences = canManagePrefs,
                    SmsReminderEnabled = model.SmsReminderEnabled,
                    EmailReminderEnabled = model.EmailReminderEnabled,
                    WhatsAppReminderEnabled = model.WhatsAppReminderEnabled,
                    HasAssignmentChange = hasAssignmentChange,
                    OriginalAssignedTo = originalAssignee,
                    NewAssignedTo = postedAssignee
                };

                var affected = await _customerService.UpdateCustomerTargetedAsync(updateRequest);
                if (affected == 0)
                    return SaveRejected(hasAssignmentChange ? StatusCodes.Status409Conflict : StatusCodes.Status404NotFound, hasAssignmentChange ? ReloadMessage : NotFoundMessage);

                savedCustomerId = id.Value;
                encryptedToken = existing?.EncryptedCustomerId;
            }
            else
            {
                var newCustomer = new CustomerEntity
                {
                    FirstName = model.FirstName.Trim(),
                    LastName = string.IsNullOrWhiteSpace(model.LastName) ? null : model.LastName.Trim(),
                    DOB = model.DOB,
                    AnniversaryDate = model.AnniversaryDate,
                    Gender = model.Gender,
                    Phone = model.Phone,
                    Email = model.Email,
                    AddressLine1 = model.AddressLine1,
                    AddressLine2 = model.AddressLine2,
                    Country = model.Country,
                    State = model.State,
                    City = model.City,
                    ZipCode = model.ZipCode,
                    IsActive = true,
                    IsDeleted = false,
                    SmsReminderEnabled = canManagePrefs ? model.SmsReminderEnabled : true,
                    EmailReminderEnabled = canManagePrefs ? model.EmailReminderEnabled : true,
                    WhatsAppReminderEnabled = canManagePrefs && model.WhatsAppReminderEnabled,
                    CreatedByUserId = ActorId,
                    AssignedTo = hasAssignmentChange ? postedAssignee : ActorId,
                    AgencyID = AgencyId
                };

                savedCustomerId = await _customerService.CreateCustomerWithEncryptedIdAsync(
                    newCustomer,
                    cid => Cryptography.EncryptUtf16UrlSafe(cid.ToString(CultureInfo.InvariantCulture)));
                encryptedToken = newCustomer.EncryptedCustomerId;
            }

            if (string.IsNullOrEmpty(encryptedToken))
                encryptedToken = Cryptography.EncryptUtf16UrlSafe(savedCustomerId.ToString(CultureInfo.InvariantCulture));

            var savedMessage = !isEdit ? "Customer saved successfully." : "Customer updated successfully.";
            var redirectUrl = CustomerSaveRedirectUrl(model.SubmitType, encryptedToken, isAdmin);

            if (WantsJsonSave())
            {
                if (isAdmin)
                {
                    return Json(new
                    {
                        success = true,
                        message = savedMessage,
                        customerId = savedCustomerId,
                        customerToken = encryptedToken,
                        redirectUrl
                    });
                }

                return Json(new
                {
                    success = true,
                    message = savedMessage,
                    redirectUrl
                });
            }

            TempData["Message"] = savedMessage;
            TempData["RowsAffected"] = "1";
            return Redirect(redirectUrl);
        }

        /// <summary>
        /// Downloads the customer and policy workbook for this tenant under DownloadImportTemplate.
        /// </summary>
        [HttpGet]
        [RequirePermission(Permissions.Customers.DownloadImportTemplate)]
        public async Task<IActionResult> DownloadImportTemplate(CancellationToken cancellationToken)
        {
            var lookups = await BuildImportLookupsAsync(cancellationToken);
            var content = CustomerImportTemplateBuilder.Build(lookups);
            return File(content, Constants.CustomerImport.ContentType, Constants.CustomerImport.FileName);
        }

        /// <summary>
        /// Narrow cascading state lookup for an authorized customer create or contact-edit form.
        /// </summary>
        [HttpGet]
        [RequirePermission(Permissions.Customers.View)]
        public async Task<IActionResult> GetStatesByCountry(int countryId)
        {
            var canCreate = await CanAsync(Permissions.Customers.Create);
            var canEditContacts = await CanAsync(Permissions.Customers.Edit)
                && await CanAsync(Permissions.Customers.ViewContactDetails)
                && await CanAsync(Permissions.Customers.EditContactDetails);
            if (!canCreate && !canEditContacts)
                return await DenyAsync(PermissionDecision.Deny(Permissions.Customers.EditContactDetails, "State lookup is restricted."));

            if (countryId <= 0)
                return Json(new List<SelectListItem>());

            var activeCountries = await _countryService.ListActiveAsync(HttpContext.RequestAborted);
            if (!activeCountries.Any(c => c.CountryID == countryId))
                return Json(new List<SelectListItem>());

            var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(countryId);
            var result = states.Select(x => new SelectListItem { Value = x.Value, Text = x.Text }).ToList();
            return Json(result);
        }

        #region Retained AgencyAdmin-only Policy Actions (Phase 14 Boundary)

        [Route("Customer/Policies")]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public async Task<IActionResult> ManagePolicies(string? cid = null)
        {
            var model = new PolicyDetailsViewModel
            {
                InsuranceTypesForGrid = await BuildInsuranceTypesForGridAsync()
            };

            if (!string.IsNullOrWhiteSpace(cid))
            {
                if (!TryResolveCustomerId(cid, out var customerId))
                {
                    ViewBag.InvalidRequest = true;
                    return View("../Customer/CustomerPolicies", model);
                }
                model = await BuildPolicyDetailsViewModelAsync(customerId);
            }

            return View("../Customer/CustomerPolicies", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public async Task<IActionResult> SavePolicies(PolicyDetailsViewModel model)
        {
            int customerId = model.CustomerID;

            var activeTypeIds = await _insuranceTypeService.GetActiveInsuranceTypeIdsAsync();
            if (activeTypeIds == null || activeTypeIds.Count == 0)
            {
                const string noTypes = "No active insurance types are configured in the system. Please configure insurance types before saving policies.";
                if (WantsJsonSave())
                    return Json(new { success = false, message = noTypes });

                TempData["Message"] = noTypes;
                TempData["RowsAffected"] = "0";
                await RepopulatePolicyDropdownsAsync(model);
                model.InsuranceTypesForGrid = await BuildInsuranceTypesForGridAsync();
                await PopulateCustomerDisplayNameAsync(model);
                return View("CustomerPolicies", model);
            }

            if (!await ValidatePostedPoliciesAgainstMasterAsync(model))
            {
                const string invalidType = "One or more policies use an inactive or invalid insurance type.";
                if (WantsJsonSave())
                    return Json(new { success = false, message = invalidType });

                TempData["Message"] = invalidType;
                TempData["RowsAffected"] = "0";
                await RepopulatePolicyDropdownsAsync(model);
                model.InsuranceTypesForGrid = await BuildInsuranceTypesForGridAsync();
                await PopulateCustomerDisplayNameAsync(model);
                return View("CustomerPolicies", model);
            }

            if (!ModelState.IsValid)
            {
                const string invalidPolicies = "Please correct the errors and try again.";
                if (WantsJsonSave())
                    return Json(new { success = false, message = invalidPolicies });

                TempData["Message"] = invalidPolicies;
                TempData["RowsAffected"] = "0";
                await RepopulatePolicyDropdownsAsync(model);
                model.InsuranceTypesForGrid = await BuildInsuranceTypesForGridAsync();
                await PopulateCustomerDisplayNameAsync(model);
                return View("CustomerPolicies", model);
            }

            var agencyId = User.GetAgencyId();
            foreach (var handler in _policyFormRegistry.All)
                await handler.SavePostedAsync(model, customerId, agencyId);

            const string policiesSaved = "Policy details saved successfully.";
            if (WantsJsonSave())
            {
                return Json(new
                {
                    success = true,
                    message = policiesSaved,
                    customerToken = Cryptography.EncryptUtf16UrlSafe(Convert.ToString(customerId)),
                    redirectUrl = Url.Action(nameof(ListOfCustomers)) ?? "/Customers",
                    policies = SavedPolicyTokens(model)
                });
            }

            TempData["Message"] = policiesSaved;
            TempData["RowsAffected"] = "1";
            return RedirectToAction(nameof(ListOfCustomers));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public async Task<IActionResult> DeletePolicy(int policyId, int customerId)
        {
            if (policyId <= 0 || customerId <= 0)
                return Json(new { success = false, message = "Invalid request." });

            var deleted = await _customerService.SoftDeletePolicyAsync(policyId, customerId);
            if (!deleted)
                return Json(new { success = false, message = "Policy not found or already removed." });

            return Json(new { success = true });
        }

        [HttpGet]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public async Task<IActionResult> GetPolicyPartial(int insuranceTypeId, int index, int policyNumber = 1)
        {
            var descriptor = await _policyFormResolver.ResolveAsync(insuranceTypeId);
            if (descriptor is null)
                return BadRequest("Invalid insurance type.");
            if (!descriptor.IsActive)
                return BadRequest("This insurance type is inactive.");

            ApplyDescriptorViewBag(descriptor, index, policyNumber);

            var basic = new PolicyBasicDetailsViewModel
            {
                InsuranceTypeID = insuranceTypeId,
                PolicyTermYears = 1,
                RenewalSmsEnabled = true,
                RenewalWhatsAppEnabled = true
            };
            basic.CompanySelectList = await GetCompanySelectListAsync(basic.InsuranceTypeID, basic.Company);

            var handler = _policyFormRegistry.Get(descriptor.FormTemplateKey);
            return PartialView(descriptor.PartialViewName, handler.CreateBlankViewModel(basic));
        }

        [HttpGet]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public Task<IActionResult> GetMotorPolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.MotorVehicleKey, index, policyNumber);

        [HttpGet]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public Task<IActionResult> GetHealthPolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.HealthKey, index, policyNumber);

        [HttpGet]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public Task<IActionResult> GetLifePolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.LifeKey, index, policyNumber);

        [HttpGet]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public Task<IActionResult> GetPersonalAccidentPolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.PersonalAccidentKey, index, policyNumber);

        #endregion

        #endregion

        #region Private Helpers

        private bool IsAgencyAdmin() => User.IsInRole(nameof(Roles.AgencyAdmin));

        private Task<IActionResult?> AuthorizeFormAsync(int? id) => TenantMasterOperation.AuthorizeAsync(
            this, _permissions, id, Permissions.Customers.Create, Permissions.Customers.Edit);

        private async Task<bool> CanAsync(string code) =>
            (await _permissions.AuthorizeAsync(code, HttpContext.RequestAborted)).IsAllowed;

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

        private IActionResult SaveRejected(int statusCode, string message)
        {
            if (WantsJsonSave())
                return StatusCode(statusCode, new { success = false, message });

            return StatusCode(statusCode, message);
        }

        private bool HasAnyFormKey(IEnumerable<string> keys) =>
            Request.HasFormContentType && keys.Any(key => Request.Form.ContainsKey(key));

        private static string ResolveAllowedSortField(string? raw, bool canContact, bool canPolicyCount)
        {
            var token = (raw ?? string.Empty).Trim().ToUpperInvariant();
            return token switch
            {
                "FIRSTNAME" => "FirstName",
                "LASTNAME" => "LastName",
                "DOB" => "DOB",
                "ISACTIVE" => "IsActive",
                "EMAIL" when canContact => "Email",
                "PHONE" when canContact => "Phone",
                "POLICYCOUNT" when canPolicyCount => "PolicyCount",
                _ => "FirstName"
            };
        }

        private static int? ReadEncryptedFormRouteId(HttpRequest request)
        {
            if (request.Query.ContainsKey("id") || request.Query.ContainsKey(nameof(CustomerViewModel.CustomerID)))
                return null;

            if (!request.RouteValues.TryGetValue("id", out var routeId))
                return 0;

            var token = Convert.ToString(routeId, CultureInfo.InvariantCulture);
            return TryResolveCustomerId(token, out var customerId) ? customerId : null;
        }

        private bool TryReadSingleEncryptedId(string? id, out int customerId)
        {
            customerId = 0;
            if (string.IsNullOrWhiteSpace(id))
                return false;

            var queryCount = Request.Query["id"].Count;
            var formCount = Request.HasFormContentType ? Request.Form["id"].Count : 0;
            var hasRoute = Request.RouteValues.ContainsKey("id");
            if (queryCount + formCount + (hasRoute ? 1 : 0) != 1)
                return false;

            return TryResolveCustomerId(id, out customerId);
        }

        private string Protect<T>(IDataProtector protector, T payload) =>
            protector.Protect(JsonSerializer.Serialize(payload));

        private CustomerFormTicket? ReadFormTicket(string? token, int id)
        {
            if (string.IsNullOrEmpty(token))
                return null;
            try
            {
                var ticket = JsonSerializer.Deserialize<CustomerFormTicket>(_formProtector.Unprotect(token));
                return ticket != null && ticket.Id == id && ticket.AgencyId == AgencyId && ticket.ActorId == ActorId
                    ? ticket
                    : null;
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        private CustomerAssignmentTicket? ReadAssignmentTicket(string? token, int id)
        {
            if (string.IsNullOrEmpty(token))
                return null;
            try
            {
                var ticket = JsonSerializer.Deserialize<CustomerAssignmentTicket>(_assignmentProtector.Unprotect(token));
                return ticket != null && ticket.Id == id && ticket.AgencyId == AgencyId && ticket.ActorId == ActorId
                    ? ticket
                    : null;
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        private async Task<CustomerImportLookups> BuildImportLookupsAsync(CancellationToken cancellationToken)
        {
            var companies = await _dropDownBinderService.GetCompanyDropdownAsync();
            var countries = await _countryService.ListActiveAsync(cancellationToken);
            var states = await _stateService.ListActiveAsync(cancellationToken);

            return new CustomerImportLookups
            {
                CompanyNames = companies
                    .Select(company => company.Text?.Trim() ?? string.Empty)
                    .Where(name => name.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                Countries = countries
                    .Where(country => !string.IsNullOrWhiteSpace(country.CountryCode))
                    .Select(country => new CustomerImportCountryOption
                    {
                        CountryId = country.CountryID,
                        Code = country.CountryCode.Trim(),
                        Name = country.CountryName?.Trim() ?? string.Empty
                    })
                    .ToList(),
                States = states
                    .Where(state => !string.IsNullOrWhiteSpace(state.StateCode))
                    .Select(state => new CustomerImportStateOption
                    {
                        CountryId = state.CountryID,
                        Code = state.StateCode.Trim(),
                        Name = state.StateName?.Trim() ?? string.Empty
                    })
                    .ToList()
            };
        }

        private async Task<(string? CountryName, string? StateName)> ResolveLocationDisplayNamesAsync(string? countryIdText, string? stateIdText)
        {
            string? countryName = null;
            string? stateName = null;

            if (int.TryParse(countryIdText, NumberStyles.None, CultureInfo.InvariantCulture, out var countryId) && countryId > 0)
            {
                var countries = await _dropDownBinderService.GetCountryDropdownAsync();
                countryName = countries.FirstOrDefault(x => x.Value == countryId.ToString(CultureInfo.InvariantCulture))?.Text;

                if (int.TryParse(stateIdText, NumberStyles.None, CultureInfo.InvariantCulture, out var stateId) && stateId > 0)
                {
                    var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(countryId);
                    stateName = states.FirstOrDefault(x => x.Value == stateId.ToString(CultureInfo.InvariantCulture))?.Text;
                }
            }

            return (countryName, stateName);
        }

        private async Task ValidateLocationReferencesAsync(CustomerViewModel model)
        {
            if (model.CountryID.HasValue && model.CountryID.Value > 0)
            {
                var countries = await _dropDownBinderService.GetCountryDropdownAsync();
                if (!countries.Any(c => c.Value == model.CountryID.Value.ToString(CultureInfo.InvariantCulture)))
                {
                    ModelState.AddModelError(nameof(model.CountryID), "Select a valid country.");
                    return;
                }

                if (model.StateID.HasValue && model.StateID.Value > 0)
                {
                    var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(model.CountryID.Value);
                    if (!states.Any(s => s.Value == model.StateID.Value.ToString(CultureInfo.InvariantCulture)))
                        ModelState.AddModelError(nameof(model.StateID), "Select a valid state for the chosen country.");
                }
            }
            else if (model.StateID.HasValue && model.StateID.Value > 0)
            {
                ModelState.AddModelError(nameof(model.StateID), "Select a country before selecting a state.");
            }
        }

        private void HydrateRedisplayModel(
            CustomerViewModel model,
            CustomerEntity? existing,
            bool canViewContact,
            bool canEditContact,
            bool canAssign,
            bool canManagePrefs,
            bool isAdmin)
        {
            model.CanViewContactDetails = canViewContact;
            model.CanEditContactDetails = canEditContact;
            model.CanAssign = canAssign;
            model.CanManageRenewalPreferences = canManagePrefs;
            model.CanManagePolicies = isAdmin;
            model.CanManageDocuments = isAdmin;
            model.StoredIsActive = existing?.IsActive ?? true;

            if (existing != null && !canManagePrefs)
            {
                model.SmsReminderEnabled = existing.SmsReminderEnabled;
                model.EmailReminderEnabled = existing.EmailReminderEnabled;
                model.WhatsAppReminderEnabled = existing.WhatsAppReminderEnabled;
            }

            if (existing != null && canViewContact && !canEditContact)
            {
                model.Phone = existing.Phone;
                model.Email = existing.Email;
                model.AddressLine1 = existing.AddressLine1;
                model.AddressLine2 = existing.AddressLine2;
                model.City = existing.City;
                model.ZipCode = existing.ZipCode;
            }
            else if (!canViewContact)
            {
                model.Phone = string.Empty;
                model.Email = null;
                model.AddressLine1 = null;
                model.AddressLine2 = null;
                model.City = null;
                model.ZipCode = null;
                model.Country = null;
                model.State = null;
                model.CountryID = null;
                model.StateID = null;
            }
        }

        private async Task PopulateFormDropdownsAsync(CustomerViewModel model, bool canEditContacts, bool canAssign, int? originalAssignee)
        {
            if (canEditContacts)
            {
                var countries = await _dropDownBinderService.GetCountryDropdownAsync();
                model.CountrySelectList = countries.Select(x => new SelectListItem
                {
                    Value = x.Value,
                    Text = x.Text,
                    Selected = model.CountryID.HasValue && x.Value == model.CountryID.Value.ToString(CultureInfo.InvariantCulture)
                }).ToList();

                model.StateSelectList = new List<SelectListItem>();
                if (model.CountryID.HasValue && model.CountryID.Value > 0)
                {
                    var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(model.CountryID.Value);
                    model.StateSelectList = states.Select(x => new SelectListItem
                    {
                        Value = x.Value,
                        Text = x.Text,
                        Selected = model.StateID.HasValue && x.Value == model.StateID.Value.ToString(CultureInfo.InvariantCulture)
                    }).ToList();
                }
            }
            else
            {
                model.CountrySelectList = new List<SelectListItem>();
                model.StateSelectList = new List<SelectListItem>();
            }

            model.SubUserSelectList = await CustomerAssignmentHelper.BuildSelectListAsync(
                canAssign, AgencyId, _subUsersService, model.AssignedTo, originalAssignee, model.IsEditMode);
        }

        private async Task<PolicyDetailsViewModel> BuildPolicyDetailsViewModelAsync(int customerId)
        {
            var model = new PolicyDetailsViewModel
            {
                CustomerID = customerId,
                InsuranceTypesForGrid = await BuildInsuranceTypesForGridAsync()
            };
            await PopulateCustomerDisplayNameAsync(model);

            var policies = await _customerService.GetPolicyDetailsByCustomerAsync(customerId);
            if (policies == null || policies.Count == 0)
                return model;

            var typeLookup = (await _insuranceTypeService.GetAllNonDeletedAsync())
                .ToDictionary(x => x.InsuranceTypeId);

            foreach (var policy in policies)
            {
                var basicDetails = _mapper.Map<PolicyBasicDetailsViewModel>(policy);
                if (basicDetails.PolicyTermYears is null)
                    basicDetails.PolicyTermYears = 1;
                var payment = await _customerService.GetPolicyPaymentsByPollicyAsync(policy.PolicyId);
                var paymentVm = payment != null ? _mapper.Map<PolicyPaymentDetailsViewModel>(payment) : null;

                basicDetails.CompanySelectList = await GetCompanySelectListAsync(basicDetails.InsuranceTypeID, basicDetails.Company);

                if (!typeLookup.TryGetValue(policy.InsuranceTypeID, out var typeEntity))
                    continue;

                var descriptor = _policyFormResolver.FromEntity(typeEntity);
                var handler = _policyFormRegistry.Get(descriptor.FormTemplateKey);
                await handler.AppendLoadedPolicyAsync(model, new PolicyFormLoadContext
                {
                    BasicDetails = basicDetails,
                    Payment = paymentVm,
                    PolicyId = policy.PolicyId
                });
            }

            return model;
        }

        private async Task<List<SelectListItem>> GetCompanySelectListAsync(int insuranceTypeId, int? selectedCompanyId)
        {
            var companies = await _dropDownBinderService.GetCompanyMappedWithInsuranceType(insuranceTypeId);
            var selected = selectedCompanyId is > 0 ? selectedCompanyId.Value.ToString() : null;
            return DropdownMapper.ToSelectListItems(companies ?? new List<DropdownItemDto>(), selected);
        }

        private static string FormatCustomerDisplayName(CustomerEntity c)
        {
            var first = string.IsNullOrWhiteSpace(c.FirstName) ? string.Empty : c.FirstName.Trim();
            var last = string.IsNullOrWhiteSpace(c.LastName) ? string.Empty : c.LastName.Trim();
            if (string.IsNullOrEmpty(first) && string.IsNullOrEmpty(last))
                return string.Empty;
            return string.IsNullOrEmpty(last) ? first : $"{first} {last}".Trim();
        }

        private async Task PopulateCustomerDisplayNameAsync(PolicyDetailsViewModel model)
        {
            if (model.CustomerID <= 0)
            {
                model.CustomerDisplayName = null;
                return;
            }

            var customer = await _customerService.GetCustomerByIdAsync(model.CustomerID);
            model.CustomerDisplayName = customer == null ? null : FormatCustomerDisplayName(customer);
        }

        private async Task RepopulatePolicyDropdownsAsync(PolicyDetailsViewModel model)
        {
            foreach (var handler in _policyFormRegistry.All)
                await handler.RepopulateDropdownsAsync(model, GetCompanySelectListAsync);
        }

        private async Task<List<InsuranceTypePolicyGridItemViewModel>> BuildInsuranceTypesForGridAsync()
        {
            var rows = await _insuranceTypeService.GetAllNonDeletedAsync();
            var list = new List<InsuranceTypePolicyGridItemViewModel>();
            foreach (var entity in rows.OrderBy(x => x.InsuranceTypeId))
            {
                var descriptor = _policyFormResolver.FromEntity(entity);
                list.Add(new InsuranceTypePolicyGridItemViewModel
                {
                    InsuranceTypeId = descriptor.InsuranceTypeId,
                    FormTemplateKey = descriptor.FormTemplateKey,
                    EnumName = descriptor.FormTemplateKey,
                    DisplayName = descriptor.DisplayName,
                    IsActive = descriptor.IsActive,
                    Slug = descriptor.Slug,
                    IconClass = descriptor.IconClass,
                    FormCollectionPrefix = descriptor.FormCollectionPrefix,
                    BindingPolicyType = descriptor.BindingPolicyType,
                    IsStandardBucket = descriptor.IsStandardBucket
                });
            }

            return list;
        }

        private async Task<IActionResult> GetLegacyTemplatePartialAsync(string templateKey, int index, int policyNumber)
        {
            var insuranceTypeId = await _policyFormResolver.GetActiveInsuranceTypeIdByTemplateKeyAsync(templateKey);
            if (insuranceTypeId is null or <= 0)
                return BadRequest("No active insurance type is configured for this form.");

            return await GetPolicyPartial(insuranceTypeId.Value, index, policyNumber);
        }

        private void ApplyDescriptorViewBag(PolicyFormDescriptor descriptor, int index, int policyNumber)
        {
            ViewBag.Index = index;
            ViewBag.PolicyNumber = policyNumber;
            ViewBag.PolicySlug = descriptor.Slug;
            ViewBag.PolicyType = descriptor.BindingPolicyType;
            ViewBag.PolicyDisplayTitle = descriptor.DisplayName;
        }

        private async Task<bool> ValidatePostedPoliciesAgainstMasterAsync(PolicyDetailsViewModel model)
        {
            var active = await _insuranceTypeService.GetActiveInsuranceTypeIdsAsync();
            var ok = true;

            foreach (var handler in _policyFormRegistry.All)
            {
                foreach (var basic in handler.EnumeratePostedBasics(model))
                {
                    if (basic.InsuranceTypeID <= 0 || basic.PolicyId > 0)
                        continue;
                    if (!active.Contains(basic.InsuranceTypeID))
                        ok = false;
                }
            }

            return ok;
        }

        private static string NormalizeCustomerStatusFilter(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var value = raw.Trim();
            if (value is "1" or "0")
                return value;

            if (value.Equals("active", StringComparison.OrdinalIgnoreCase))
                return "1";

            if (value.Equals("inactive", StringComparison.OrdinalIgnoreCase))
                return "0";

            return string.Empty;
        }

        private static bool TryResolveCustomerId(string? encryptedId, out int customerId)
        {
            customerId = 0;
            if (string.IsNullOrWhiteSpace(encryptedId))
                return false;

            try
            {
                var plain = Cryptography.DecryptUtf16(encryptedId);
                return !string.IsNullOrEmpty(plain)
                    && int.TryParse(plain, out customerId)
                    && customerId > 0;
            }
            catch
            {
                customerId = 0;
                return false;
            }
        }

        private async Task HydrateLocationNamesFromIdsAsync(CustomerViewModel model)
        {
            if (model.CountryID.HasValue && model.CountryID.Value > 0)
            {
                var countries = await _dropDownBinderService.GetCountryDropdownAsync();
                var selectedCountry = countries.FirstOrDefault(x => x.Value == model.CountryID.Value.ToString(CultureInfo.InvariantCulture));
                model.Country = selectedCountry?.Value;
            }
            else
            {
                model.Country = null;
            }

            if (model.CountryID.HasValue && model.CountryID.Value > 0 && model.StateID.HasValue && model.StateID.Value > 0)
            {
                var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(model.CountryID.Value);
                var selectedState = states.FirstOrDefault(x => x.Value == model.StateID.Value.ToString(CultureInfo.InvariantCulture));
                model.State = selectedState?.Value;
            }
            else
            {
                model.State = null;
            }
        }

        private bool WantsJsonSave() =>
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        private string CustomerSaveRedirectUrl(string? submitType, string encryptedCustomerToken, bool canManagePolicies)
        {
            if (canManagePolicies && string.Equals(submitType, SubmitCustomerWithPolicies, StringComparison.OrdinalIgnoreCase))
                return Url.Action("ManagePolicies", new { cid = encryptedCustomerToken }) ?? "/Customer/Policies";

            return Url.Action(nameof(ListOfCustomers)) ?? "/Customers";
        }

        private static object? ReadCell(Dictionary<string, object> row, string field) =>
            row.FirstOrDefault(cell => string.Equals(cell.Key, field, StringComparison.OrdinalIgnoreCase)).Value;

        private static List<object> SavedPolicyTokens(PolicyDetailsViewModel model)
        {
            var policies = new List<object>();
            AddSavedPolicies(policies, "MotorPolicies", model.MotorPolicies);
            AddSavedPolicies(policies, "HealthPolicies", model.HealthPolicies);
            AddSavedPolicies(policies, "LifePolicies", model.LifePolicies);
            AddSavedPolicies(policies, "PersonalAccidentPolicies", model.PersonalAccidentPolicies);
            AddSavedPolicies(policies, "FirePolicies", model.FirePolicies);
            AddSavedPolicies(policies, "BurglaryPolicies", model.BurglaryPolicies);
            AddSavedPolicies(policies, "WorkmenCompPolicies", model.WorkmenCompPolicies);
            AddSavedPolicies(policies, "StandardPolicies", model.StandardPolicies);
            return policies;
        }

        private static void AddSavedPolicies<TPolicy>(List<object> policies, string prefix, List<TPolicy>? items)
            where TPolicy : class, ICommonPolicyForm
        {
            if (items == null)
                return;

            for (var index = 0; index < items.Count; index++)
            {
                var policyId = items[index].BasicDetails?.PolicyId ?? 0;
                if (policyId <= 0)
                    continue;

                policies.Add(new
                {
                    owner = prefix + "[" + index + "]",
                    policyId,
                    policyToken = Cryptography.EncryptUtf16UrlSafe(Convert.ToString(policyId))
                });
            }
        }

        private sealed record CustomerFormTicket(
            int Id,
            int AgencyId,
            int ActorId,
            int? OriginalAssignee,
            bool CanAssign,
            bool CanViewContact,
            bool CanEditContact,
            bool CanManageRenewalPrefs);

        private sealed record CustomerAssignmentTicket(
            int Id,
            int AgencyId,
            int ActorId,
            int? OriginalAssignee);

        #endregion
    }
}
