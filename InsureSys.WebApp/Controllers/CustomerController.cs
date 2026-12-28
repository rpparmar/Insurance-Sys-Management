using AutoMapper;
using Insurancesys.web.CustomerImport;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using Insurancesys.web.PolicyForms;
using Insurancesys.web.Utility;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PolicyForms;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.PolicyForms;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Controllers
{
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = "SuperAdmin,AgencyAdmin")]
    public class CustomerController(
        IMapper mapper,
        ICustomerService customerService,
        IDropDownBinderService dropDownBinderService,
        IInsuranceTypeService insuranceTypeService,
        IPolicyFormResolver policyFormResolver,
        IPolicyFormRegistry policyFormRegistry,
        ISubUsersService subUsersService,
        ICountryService countryService,
        IStateService stateService) : Controller
    {
        private readonly IMapper _mapper = mapper;
        private readonly ICustomerService _customerService = customerService;
        private readonly IDropDownBinderService _dropDownBinderService = dropDownBinderService;
        private readonly IInsuranceTypeService _insuranceTypeService = insuranceTypeService;
        private readonly IPolicyFormResolver _policyFormResolver = policyFormResolver;
        private readonly IPolicyFormRegistry _policyFormRegistry = policyFormRegistry;
        private readonly ISubUsersService _subUsersService = subUsersService;
        private readonly ICountryService _countryService = countryService;
        private readonly IStateService _stateService = stateService;

        [Route("Customers")]
        public IActionResult ListOfCustomers()
        {
            return View("../Customer/ListOfCustomers");
        }

        [Route("Customer/Policies")]
        public async Task<IActionResult> ManagePolicies(string? cid = null)
        {
            var model = new PolicyDetailsViewModel
            {
                InsuranceTypesForGrid = await BuildInsuranceTypesForGridAsync()
            };

            if (!string.IsNullOrWhiteSpace(cid))
            {
                _ = int.TryParse(Cryptography.DecryptUtf16(cid), out int customerId);
                if (customerId <= 0)
                {
                    ViewBag.InvalidRequest = true;
                    return View("../Customer/CustomerPolicies", model);
                }
                model = await BuildPolicyDetailsViewModelAsync(customerId);
            }

            return View("../Customer/CustomerPolicies", model);
        }

        [HttpPost]
        public async Task<IActionResult> GetData()
        {
            var result = await DataTableHelper.BuildGridResponseAsync(
                Request,
                _customerService.GetAllAsync,
                request =>
                {
                    var statusFilter = NormalizeCustomerStatusFilter(
                        DataTableHelper.SearchSortValue(request.Form, "statusFilter"));
                    return new Dictionary<string, object>
                    {
                        ["@StatusFilter"] = statusFilter
                    };
                });
            return Json(result);
        }

        /// <summary>
        /// Soft-deletes a customer. <paramref name="id"/> is the encrypted token (same as <c>EncryptedCustomerId</c>).
        /// </summary>
        [HttpDelete]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return new JsonResult(false);

            string? plain;
            try
            {
                plain = Cryptography.DecryptUtf16(id);
            }
            catch
            {
                return new JsonResult(false);
            }

            if (string.IsNullOrEmpty(plain) || !int.TryParse(plain, out var customerId) || customerId <= 0)
                return new JsonResult(false);

            var rows = await _customerService.DeleteAsync(customerId);
            return new JsonResult(Convert.ToBoolean(rows));
        }

        /// <summary>
        /// Activates or deactivates a customer.
        /// <paramref name="id"/> is the encrypted token (same as <c>EncryptedCustomerId</c>).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(string id, bool status)
        {
            if (!TryResolveCustomerId(id, out var customerId))
                return Json(new { success = false, message = "Invalid customer reference." });

            var rows = await _customerService.UpdateStatusAsync(customerId, status);
            if (rows <= 0)
                return Json(new { success = false, message = "Customer not found or already removed." });

            return Json(new { success = true, message = Constants.ScriptMessages.MsgStatusChangeSuccess });
        }

        [HttpGet("Customer/Add")]
        [HttpGet("Customer/Edit/{id}")]
        public async Task<IActionResult> AddEditCustomer(string? id = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                var newModel = new CustomerViewModel
                {
                    IsEditMode = false,
                    IsActive = true
                };
                await PopulateCountryStateDropdownsAsync(newModel);
                return View("../Customer/AddEditCustomer", newModel);
            }

            _ = int.TryParse(Cryptography.DecryptUtf16(id), out int customerId);
            if (customerId <= 0)
            {
                TempData["Message"] = "Invalid customer reference.";
                TempData["RowsAffected"] = "0";
                return RedirectToAction(nameof(ListOfCustomers));
            }

            var entity = await _customerService.GetCustomerByIdAsync(customerId);
            if (entity == null)
            {
                TempData["Message"] = "Customer not found.";
                TempData["RowsAffected"] = "0";
                return RedirectToAction(nameof(ListOfCustomers));
            }

            var model = _mapper.Map<CustomerViewModel>(entity);
            model.IsEditMode = true;
            await PopulateCountryStateDropdownsAsync(model);
            return View("../Customer/AddEditCustomer", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCustomer(CustomerViewModel model)
        {
            var storedAssignedTo = await GetStoredCustomerAssignedToAsync(model);
            var isEdit = model.IsEditMode && model.CustomerID > 0;
            var resolution = await MappedAgencyUser.ResolveAsync(
                User, _subUsersService, model.AssignedTo, isEdit, storedAssignedTo);
            if (!resolution.IsValid)
                ModelState.AddModelError(nameof(model.AssignedTo), Constants.SubUserMapping.SelectFromAgency);

            if (!ModelState.IsValid)
            {
                var invalidMessage = resolution.IsValid
                    ? "Please correct the errors and try again."
                    : Constants.SubUserMapping.SelectFromAgency;
                if (WantsJsonSave())
                    return Json(new { success = false, message = invalidMessage });

                TempData["Message"] = invalidMessage;
                TempData["RowsAffected"] = "0";
                await PopulateCountryStateDropdownsAsync(model);
                return View("AddEditCustomer", model);
            }

            var customer = await SaveOrUpdateCustomer(model, resolution.UserId);
            if (customer is null || customer.CustomerID <= 0)
            {
                const string saveFailed = "Failed to save customer. Please try again.";
                if (WantsJsonSave())
                    return Json(new { success = false, message = saveFailed });

                TempData["Message"] = saveFailed;
                TempData["RowsAffected"] = "0";
                await PopulateCountryStateDropdownsAsync(model);
                return View("AddEditCustomer", model);
            }

            var savedMessage = !model.IsEditMode && customer.CustomerID > 0
                ? "Customer saved successfully."
                : "Customer updated successfully.";
            var customerToken = Cryptography.EncryptUtf16UrlSafe(Convert.ToString(customer.CustomerID));
            var redirectUrl = CustomerSaveRedirectUrl(model.SubmitType, customer);

            if (WantsJsonSave())
            {
                return Json(new
                {
                    success = true,
                    message = savedMessage,
                    customerId = customer.CustomerID,
                    customerToken,
                    redirectUrl
                });
            }

            TempData["Message"] = savedMessage;
            TempData["RowsAffected"] = "1";
            return Redirect(redirectUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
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

        #region AJAX calls

        /// <summary>
        /// Downloads the customer and policy workbook for this tenant. AgencyAdmin only.
        /// Insurer, country, and state dropdowns come from the tenant masters.
        /// </summary>
        [HttpGet]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = nameof(Roles.AgencyAdmin))]
        public async Task<IActionResult> DownloadImportTemplate(CancellationToken cancellationToken)
        {
            var lookups = await BuildImportLookupsAsync(cancellationToken);
            var content = CustomerImportTemplateBuilder.Build(lookups);
            return File(content, Constants.CustomerImport.ContentType, Constants.CustomerImport.FileName);
        }

        /// <summary>Active companies, countries, and states for the import template dropdowns.</summary>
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

        [HttpGet]
        public async Task<IActionResult> GetStatesByCountry(int countryId)
        {
            if (countryId <= 0)
                return Json(new List<SelectListItem>());

            var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(countryId);
            var result = states.Select(x => new SelectListItem { Value = x.Value, Text = x.Text }).ToList();
            return Json(result);
        }

        /// <summary>
        /// Immediately soft-deletes a single existing policy.
        /// Called via AJAX on remove button confirmation.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePolicy(int policyId, int customerId)
        {
            if (policyId <= 0 || customerId <= 0)
                return Json(new { success = false, message = "Invalid request." });

            var deleted = await _customerService.SoftDeletePolicyAsync(policyId, customerId);
            if (!deleted)
                return Json(new { success = false, message = "Policy not found or already removed." });

            return Json(new { success = true });
        }

        /// <summary>Loads the policy partial for a master insurance type using its form-template key.</summary>
        /// <param name="insuranceTypeId">Master primary key (not an enum value).</param>
        /// <param name="index">Model-binding collection index.</param>
        /// <param name="policyNumber">1-based display number.</param>
        [HttpGet]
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
        public Task<IActionResult> GetMotorPolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.MotorVehicleKey, index, policyNumber);

        [HttpGet]
        public Task<IActionResult> GetHealthPolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.HealthKey, index, policyNumber);

        [HttpGet]
        public Task<IActionResult> GetLifePolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.LifeKey, index, policyNumber);

        [HttpGet]
        public Task<IActionResult> GetPersonalAccidentPolicyPartial(int index, int policyNumber = 1) =>
            GetLegacyTemplatePartialAsync(PolicyFormCatalog.PersonalAccidentKey, index, policyNumber);

        #endregion

        /// <summary>
        /// Inserts or updates a customer. <paramref name="mappedUserId"/> is the assignee's AgencyUsers.UserId.
        /// A customer created from a lead uses this choice, not the lead's AssignedTo.
        /// CreatedByUserId is set only on insert from the signed-in user and is not copied from the lead.
        /// AgencyID is the signed-in agency. A stored value is kept on update.
        /// </summary>
        private async Task<CustomerEntity?> SaveOrUpdateCustomer(CustomerViewModel model, int? mappedUserId)
        {
            await HydrateLocationNamesFromIdsAsync(model);
            var customer = _mapper.Map<CustomerEntity>(model);
            customer.AssignedTo = mappedUserId;
            customer.AgencyID = User.GetAgencyId();

            if (model.IsEditMode && model.CustomerID > 0)
            {
                customer.CustomerID = model.CustomerID;
                await UpdateCustomerIdForEncryptedValue(customer.CustomerID);
                return await _customerService.UpdateCustomerAsync(customer);
            }

            customer.CreatedByUserId = User.GetCreatorAgencyUserId();
            customer.CustomerID = await _customerService.AddCustomer(customer);
            await UpdateCustomerIdForEncryptedValue(customer.CustomerID);
            return customer;
        }

        /// <summary>
        /// The AssignedTo already stored on the customer being edited. Null on insert.
        /// </summary>
        private async Task<int?> GetStoredCustomerAssignedToAsync(CustomerViewModel model)
        {
            if (!model.IsEditMode || model.CustomerID <= 0)
                return null;

            var existing = await _customerService.GetCustomerByIdAsync(model.CustomerID);
            return existing?.AssignedTo;
        }

        private async Task UpdateCustomerIdForEncryptedValue(int customerId = 0)
        {
            if (customerId > 0)
            {
                var encryptedId = Cryptography.EncryptUtf16UrlSafe(Convert.ToString(customerId));
                await _customerService.UpdateEncryptedIdAsync(customerId, encryptedId);
            }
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

        /// <summary>Builds the insurer list for one policy type and marks the saved company id.</summary>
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

        /// <summary>Legacy wrapper endpoints resolve by template key, never by hardcoded identity.</summary>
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

        /// <summary>
        /// Accepts only the listing filter values the customer grid posts.
        /// Anything else is treated as "all" so the stored procedure keeps its previous result set.
        /// </summary>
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

        /// <summary>
        /// Resolves the encrypted customer token used by list actions back to the integer key.
        /// </summary>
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

        private async Task PopulateCountryStateDropdownsAsync(CustomerViewModel model)
        {
            var countries = await _dropDownBinderService.GetCountryDropdownAsync();
            model.CountrySelectList = countries.Select(x => new SelectListItem
            {
                Value = x.Value,
                Text = x.Text,
                Selected = model.CountryID.HasValue && x.Value == model.CountryID.Value.ToString()
            }).ToList();

            if (!model.CountryID.HasValue && !string.IsNullOrWhiteSpace(model.Country))
            {
                var selectedCountry = countries.FirstOrDefault(x => string.Equals(x.Value, model.Country, StringComparison.OrdinalIgnoreCase));
                if (selectedCountry != null && int.TryParse(selectedCountry.Value, out int selectedCountryId))
                {
                    model.CountryID = selectedCountryId;
                }
            }

            model.StateSelectList = new List<SelectListItem>();
            if (model.CountryID.HasValue && model.CountryID.Value > 0)
            {
                var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(model.CountryID.Value);
                if (!model.StateID.HasValue && !string.IsNullOrWhiteSpace(model.State))
                {
                    var selectedState = states.FirstOrDefault(x => string.Equals(x.Value, model.State, StringComparison.OrdinalIgnoreCase));
                    if (selectedState != null && int.TryParse(selectedState.Value, out int selectedStateId))
                    {
                        model.StateID = selectedStateId;
                    }
                }

                model.StateSelectList = states.Select(x => new SelectListItem
                {
                    Value = x.Value,
                    Text = x.Text,
                    Selected = model.StateID.HasValue && x.Value == model.StateID.Value.ToString()
                }).ToList();
            }

            var storedAssignedTo = await GetStoredCustomerAssignedToAsync(model);
            var isEdit = model.IsEditMode && model.CustomerID > 0;
            model.SubUserSelectList = await MappedAgencyUser.BuildSelectListAsync(
                User, _subUsersService, model.AssignedTo, storedAssignedTo, isEdit);
        }

        private async Task HydrateLocationNamesFromIdsAsync(CustomerViewModel model)
        {
            if (model.CountryID.HasValue && model.CountryID.Value > 0)
            {
                var countries = await _dropDownBinderService.GetCountryDropdownAsync();
                var selectedCountry = countries.FirstOrDefault(x => x.Value == model.CountryID.Value.ToString());
                model.Country = selectedCountry?.Value;
            }

            if (model.CountryID.HasValue && model.CountryID.Value > 0 && model.StateID.HasValue && model.StateID.Value > 0)
            {
                var states = await _dropDownBinderService.GetStateDropdownByCountryAsync(model.CountryID.Value);
                var selectedState = states.FirstOrDefault(x => x.Value == model.StateID.Value.ToString());
                model.State = selectedState?.Value;
            }
            else
            {
                model.State = null;
            }
        }

        /// <summary>
        /// True when the browser asked to save first and upload documents only after that save succeeds.
        /// </summary>
        private bool WantsJsonSave() =>
            string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Same destinations as the normal customer save redirect.
        /// </summary>
        private string CustomerSaveRedirectUrl(string? submitType, CustomerEntity customer)
        {
            if (string.Equals(submitType, "customerwithpolicies", StringComparison.OrdinalIgnoreCase))
            {
                var cid = !string.IsNullOrEmpty(customer.EncryptedCustomerId)
                    ? customer.EncryptedCustomerId
                    : Cryptography.EncryptUtf16UrlSafe(Convert.ToString(customer.CustomerID));
                return Url.Action("ManagePolicies", new { cid }) ?? "/Customer/Policies";
            }

            return Url.Action(nameof(ListOfCustomers)) ?? "/Customers";
        }

        /// <summary>
        /// Policy ids written back by save, keyed by the documents card owner on the policies form.
        /// </summary>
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

        /// <summary>
        /// Adds one saved policy token for each posted row that received a policy id.
        /// </summary>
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
    }
}
