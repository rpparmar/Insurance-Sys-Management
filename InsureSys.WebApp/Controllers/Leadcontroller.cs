using AutoMapper;
using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using Insurancesys.web.Models.Common;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Data;
using System.Diagnostics.Metrics;
using System.Text.RegularExpressions;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Insurancesys.web.Controllers
{
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = "SuperAdmin,AgencyAdmin,Agent")] // Use cookie authentication
    public class LeadController : Controller
    {
        private readonly ILeadService _leadService;
        private readonly IDropDownBinderService _dropDownBinderService;
        private readonly ISubUsersService _subUsersService;
        private readonly ICustomerService _customerService;
        private readonly ILogger<LeadController> _logger;
        private readonly IMapper _mapper;
        public LeadController(
             ILeadService leadService,
             IMapper mapper,
             IDropDownBinderService dropDownBinderService,
             ISubUsersService subUsersService,
             ICustomerService customerService,
             ILogger<LeadController> logger)
        {
            _leadService = leadService;
            _mapper = mapper;
            _dropDownBinderService = dropDownBinderService;
            _subUsersService = subUsersService;
            _customerService = customerService;
            _logger = logger;
        }
        [Route("Leads")]
        public IActionResult ListOfLeads()
        {            
            return View("../Customer/ListOfLeads");
        }

        [HttpPost]
        public async Task<IActionResult> GetData()
        {
            var result = await DataTableHelper.BuildGridResponseAsync(
                Request,
                _leadService.GetAllAsync,
                request =>
                {
                    var leadListMode = NormalizeLeadListMode(
                        DataTableHelper.SearchSortValue(request.Form, "leadListMode"));
                    return new Dictionary<string, object>
                    {
                        ["@LeadListMode"] = leadListMode
                    };
                });
            return Json(result);
        }

        /// <summary>
        /// Creates a customer from the lead without opening a form. Only an Agency Admin may call it.
        /// ConvertedCustomerID is the customer created from this lead. The lead stays active.
        /// AssignedTo is copied from the lead. CreatedByUserId is the signed-in user.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme, Roles = "AgencyAdmin")]
        public async Task<IActionResult> ConvertToCustomer(int leadId)
        {
            if (leadId <= 0)
                return Json(new { success = false, message = Constants.LeadConversion.LeadNotFound });

            var lead = await _leadService.GetByIdAsync(leadId);
            if (lead == null || lead.IsDeleted == true)
                return Json(new { success = false, message = Constants.LeadConversion.LeadNotFound });

            try
            {
                var existing = await _customerService.GetCustomerByLeadIdAsync(leadId);
                if (existing != null)
                {
                    return Json(new
                    {
                        success = false,
                        message = Constants.LeadConversion.AlreadyCustomer,
                        encryptedCustomerId = existing.EncryptedCustomerId
                    });
                }

                var (addressLine1, addressLine2) = SplitLeadAddress(lead.Address);
                var creatorId = User.GetCreatorAgencyUserId();
                var customer = new CustomerEntity
                {
                    FirstName = lead.FirstName ?? string.Empty,
                    LastName = lead.LastName,
                    Phone = PhoneFromLead(lead.PhoneNumber),
                    Email = lead.Email,
                    AddressLine1 = addressLine1,
                    AddressLine2 = addressLine2,
                    LeadID = leadId,
                    IsActive = true,
                    IsDeleted = false,
                    SmsReminderEnabled = true,
                    EmailReminderEnabled = true,
                    WhatsAppReminderEnabled = false,
                    CreatedByUserId = creatorId,
                    AgencyID = User.GetAgencyId(),
                    AssignedTo = lead.AssignedTo
                };

                var customerId = await _customerService.AddCustomer(customer);
                if (customerId <= 0)
                    return Json(new { success = false, message = Constants.LeadConversion.Failed });

                var encryptedCustomerId = Cryptography.EncryptUtf16UrlSafe(Convert.ToString(customerId));
                await _customerService.UpdateEncryptedIdAsync(customerId, encryptedCustomerId);
                var stored = await _leadService.SetConvertedCustomerAsync(leadId, customerId);
                if (stored <= 0)
                    return Json(new { success = false, message = Constants.LeadConversion.Failed });

                return Json(new
                {
                    success = true,
                    encryptedCustomerId,
                    message = Constants.LeadConversion.Converted
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lead conversion failed for lead {LeadId}.", leadId);
                return Json(new { success = false, message = Constants.LeadConversion.Failed });
            }
        }

        [HttpGet("Leads/Add")]
        [HttpGet("Leads/Edit/{id}")]
        public async Task<ActionResult> AddEditLeads(string id = "")
        {
            LeadViewModel model = new();
            if (!string.IsNullOrEmpty(id))
            {
                if (int.TryParse(id, out int _id) && _id > 0)
                {
                    var leaddto = await _leadService.GetByIdAsync(Convert.ToInt16(_id));
                    if (leaddto != null)
                    {
                        model = _mapper.Map<LeadViewModel>(leaddto);
                        //HttpContext.Session.SetString("Original_CountryName", model.CountryName);
                        model.IsEditMode = true;
                    }
                    else
                    {
                        //SetTempDataForNoRecord();
                        //HttpContext.Session.SetString("Original_CountryName", "");
                        return RedirectToAction("ListOfLeads");
                    }
                }
                else
                {
                    //SetTempDataForNoRecord();
                    //HttpContext.Session.SetString("Original_CountryName", "");
                    return RedirectToAction("ListOfLeads");
                }
            }
            else
            {
                model.IsEditMode = false;
                model.IsActive = true;
                //HttpContext.Session.SetString("Original_CountryName", "");
            }
            model = await BindDropdowns(model, model.AssignedTo);
            return View("../Customer/AddEditLeads", model);
        }

        /// <summary>
        /// Inserts or updates a lead. AssignedTo is the mapped AgencyUsers.UserId resolved before the write.
        /// CreatedByUserId is the inserter and is taken from the signed-in user on insert only.
        /// AgencyID is the signed-in agency. A stored value is kept on update.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveLead(LeadViewModel model, bool saveAndExit = true)
        {
            var isEdit = model.IsEditMode && model.LeadID > 0;
            var storedAssignedTo = await GetStoredLeadAssignedToAsync(model);
            var resolution = await MappedAgencyUser.ResolveAsync(
                User, _subUsersService, model.AssignedTo, isEdit, storedAssignedTo);

            if (!ModelState.IsValid || !resolution.IsValid)
            {
                if (!resolution.IsValid)
                {
                    TempData["Message"] = Constants.SubUserMapping.SelectFromAgency;
                    TempData["RowsAffected"] = 0;
                }

                model = await BindDropdowns(model, storedAssignedTo);
                // Extract all model state errors
                var errors = ModelState
                    .Where(x => x.Value?.Errors?.Count > 0)
                    .SelectMany(x => x.Value!.Errors
                        .Select(error => new { Key = x.Key, ErrorMessage = error.ErrorMessage }))
                    .ToList();
                foreach (var error in errors)
                {
                    ModelState.AddModelError(error.Key, error.ErrorMessage);
                }

                if (!resolution.IsValid)
                    ModelState.AddModelError(nameof(model.AssignedTo), Constants.SubUserMapping.SelectFromAgency);

                return View("../Customer/AddEditLeads", model);
            }
            var lead = _mapper.Map<LeadEntity>(model);
            lead.AssignedTo = resolution.UserId;
            lead.AgencyID = User.GetAgencyId();
            if (isEdit)
            {
                #region Update
                lead.CreatedByUserId = await GetStoredLeadCreatedByUserIdAsync(model);
                int rowsaffected = await _leadService.UpdateAsync(lead);
                TempData["RowsAffected"] = rowsaffected;
                if (rowsaffected > 0)
                    TempData["Message"] = Constants.SuccessMessages.MsgUpdateSuccess;
                else
                    TempData["Message"] = Constants.ErrorMessages.MsgUpdateFailure;
                #endregion
            }
            else
            {
                #region Insert
                lead.CreatedByUserId = User.GetCreatorAgencyUserId();
                int rowsaffected = await _leadService.AddAsync(lead);
                TempData["RowsAffected"] = rowsaffected;
                if (rowsaffected > 0)
                    TempData["Message"] = Constants.SuccessMessages.MsgInsertSuccess;
                else
                    TempData["Message"] = Constants.ErrorMessages.MsgInsertFailure;
                #endregion
            }
            if (saveAndExit)
            {
                return RedirectToAction("ListOfLeads");
            }
            else if (model.IsEditMode)
            {
                return RedirectToAction("AddEditLeads", new RouteValueDictionary(new { id = model.LeadID }));
            }
            else
            {
                return RedirectToAction("AddEditLeads");
            }
        }

        [HttpDelete]
        public async Task<IActionResult> Delete(int id)
        {
            bool status = Convert.ToBoolean(await _leadService.DeleteAsync(id));
            return new JsonResult(status);
        }
        [HttpPost]        
        public async Task<List<SelectListItem>> GetCompaniesByPolicyType(int insuranceTypeId)
        {
            return await GetCompanyDropdown(insuranceTypeId);
        }
        #region Helper methods

        /// <summary>
        /// Accepts only the lead list filter. 1 shows converted leads. Anything else shows leads that are not converted.
        /// </summary>
        private static string NormalizeLeadListMode(string? raw)
        {
            return string.Equals(raw?.Trim(), "1", StringComparison.Ordinal) ? "1" : "0";
        }

        private async Task<LeadViewModel> BindDropdowns(LeadViewModel model, int? storedAssignedTo)
        {
            int.TryParse(model.PolicyTypeID, out int insuranceTypeId);
            model.lstCompanies = await GetCompanyDropdown(insuranceTypeId);
            model.lstInsuranceType = await GetInsuranceTypeDropdown(model);
            model.lstLeadStatus = await GetLeadStatusDropdown(model);
            model.SubUserSelectList = await MappedAgencyUser.BuildSelectListAsync(
                User, _subUsersService, model.AssignedTo, storedAssignedTo, model.IsEditMode && model.LeadID > 0);
            return model;
        }

        /// <summary>
        /// The AssignedTo already stored on the lead being edited. Null on insert.
        /// </summary>
        private async Task<int?> GetStoredLeadAssignedToAsync(LeadViewModel model)
        {
            if (!model.IsEditMode || model.LeadID <= 0)
                return null;

            var existing = await _leadService.GetByIdAsync(model.LeadID);
            return existing?.AssignedTo;
        }

        /// <summary>
        /// The CreatedByUserId already stored on the lead being edited. Null on insert.
        /// </summary>
        private async Task<int?> GetStoredLeadCreatedByUserIdAsync(LeadViewModel model)
        {
            if (!model.IsEditMode || model.LeadID <= 0)
                return null;

            var existing = await _leadService.GetByIdAsync(model.LeadID);
            return existing?.CreatedByUserId;
        }
        private async Task<List<SelectListItem>> GetCompanyDropdown(int insuranceTypeId)
        {
            var companies = await _dropDownBinderService.GetCompanyMappedWithInsuranceType(insuranceTypeId);
            return DropdownMapper.ToSelectListItems(companies ?? new List<DropdownItemDto>());            
        }

        private async Task<List<SelectListItem>> GetInsuranceTypeDropdown(LeadViewModel model)
        {            
            var insuranceTypes = await _dropDownBinderService.GetInsuranceTypeDropdownAsync();
            return DropdownMapper.ToSelectListItems(insuranceTypes ?? new List<DropdownItemDto>());
        }
        private async Task<List<SelectListItem>> GetLeadStatusDropdown(LeadViewModel model)
        {
            var listofLeadStatus = await _dropDownBinderService.GetLeadStatusDropdownAsync();
            return DropdownMapper.ToSelectListItems(listofLeadStatus ?? new List<DropdownItemDto>());
        }

        /// <summary>
        /// Copies a lead phone only when it is a 10-digit mobile number starting with 6-9.
        /// Any other value becomes an empty phone because CustomersInfo.Phone cannot be null.
        /// </summary>
        private static string PhoneFromLead(string? phoneNumber)
        {
            if (string.IsNullOrEmpty(phoneNumber))
                return string.Empty;

            return Regex.IsMatch(phoneNumber, Constants.LeadConversion.MobilePhonePattern)
                ? phoneNumber
                : string.Empty;
        }

        /// <summary>
        /// Splits the lead address across the two customer address lines.
        /// </summary>
        private static (string? Line1, string? Line2) SplitLeadAddress(string? address)
        {
            if (string.IsNullOrEmpty(address))
                return (null, null);

            var lineLength = Constants.LeadConversion.AddressLineLength;
            var line1 = address.Length <= lineLength ? address : address[..lineLength];
            if (address.Length <= lineLength)
                return (line1, null);

            var remainder = address.Length - lineLength;
            var take = remainder > lineLength ? lineLength : remainder;
            return (line1, address.Substring(lineLength, take));
        }
        #endregion
    }
}
