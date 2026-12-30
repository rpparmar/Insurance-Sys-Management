using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace Insurancesys.web.Controllers
{
    /// <summary>
    /// AgencyAdmin employee listing, create, edit, delete, and agency-role assignment.
    /// </summary>
    [Authorize(Roles = "AgencyAdmin", AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public class SubUsersController : Controller
    {
        private const string SessionOriginalUsername = "Original_SubUserUserName";

        private readonly ISubUsersService _subUsersService;
        private readonly IAgencyUserRoleAssignmentService _assignmentService;
        private readonly IEmployeePermissionResolver _permissionResolver;
        private readonly IEmployeePermissionOverrideService _overrideService;
        private readonly IPermissionCacheInvalidator _permissionCacheInvalidator;
        private readonly ILogger<SubUsersController> _logger;

        /// <summary>
        /// Creates the controller with Master employee services, tenant assignment orchestration, and permission resolution.
        /// </summary>
        public SubUsersController(
            ISubUsersService subUsersService,
            IAgencyUserRoleAssignmentService assignmentService,
            IEmployeePermissionResolver permissionResolver,
            IEmployeePermissionOverrideService overrideService,
            IPermissionCacheInvalidator permissionCacheInvalidator,
            ILogger<SubUsersController> logger)
        {
            _subUsersService = subUsersService;
            _assignmentService = assignmentService;
            _permissionResolver = permissionResolver;
            _overrideService = overrideService;
            _permissionCacheInvalidator = permissionCacheInvalidator;
            _logger = logger;
        }

        #region Public API Endpoints
        /// <summary>
        /// Renders the Sub Users listing. Assigned roles are loaded with the grid request.
        /// </summary>
        [Route("SubUsers")]
        [HttpGet]
        public IActionResult SubUsersList()
        {
            return View("SubUsersList");
        }

        /// <summary>
        /// Serves the Master employee grid and enriches the current page with one tenant assignment lookup.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> GetData()
        {
            var agencyId = GetAgencyIdOrDefault();
            if (agencyId <= 0)
                return Json(new { iTotalRecords = 0, iTotalDisplayRecords = 0, data = new List<object>() });

            var result = await DataTableHelper.BuildGridResponseAsync(
                Request,
                _subUsersService.GetSubUsersGridAsync,
                extraParamsFunc: _ => new Dictionary<string, object> { ["@AgencyId"] = agencyId }
            );

            try
            {
                await _assignmentService.EnrichSubUserGridAsync(result.data);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Sub user listing could not load agency role assignments.");
                foreach (var row in result.data)
                {
                    row["AssignmentLookupFailed"] = true;
                    row["AssignedRoleDisplay"] = Constants.AgencyUserRoles.UnavailableLabel;
                    row["AssignedRoleName"] = Constants.AgencyUserRoles.UnavailableLabel;
                    row["AssignedRoleIsActive"] = false;
                }
            }

            return Json(result);
        }

        /// <summary>
        /// Opens Add Sub User or Edit Sub User, including the optional Assigned Role dropdown.
        /// </summary>
        [HttpGet("SubUsers/Add")]
        [HttpGet("SubUsers/Edit/{id:int}")]
        public async Task<IActionResult> AddEditSubUser(int id = 0)
        {
            if (!TryGetCaller(out var agencyId, out _))
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            if (id <= 0)
            {
                HttpContext.Session.SetString(SessionOriginalUsername, "");
                var model = new SubUserViewModel
                {
                    IsEditMode = false,
                    IsActive = true,
                    Role = (int)Roles.Agent
                };
                await PopulateAssignmentFormAsync(model, userId: null);
                ViewBag.RoleSelectList = BuildRoleSelectList();
                return View("AddEditSubUser", model);
            }

            var entity = await _subUsersService.GetSubUserByIdAsync(id, agencyId);
            if (entity == null)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            HttpContext.Session.SetString(SessionOriginalUsername, entity.Username);
            var vm = new SubUserViewModel
            {
                UserId = entity.UserId,
                UserName = entity.Username,
                Role = entity.Role,
                FirstName = entity.FirstName ?? string.Empty,
                MiddleName = entity.MiddleName,
                LastName = entity.LastName ?? string.Empty,
                Email = entity.Email,
                IsActive = entity.IsActive,
                IsEditMode = true
            };

            await PopulateAssignmentFormAsync(vm, entity.UserId);
            ViewBag.RoleSelectList = BuildRoleSelectList();
            return View("AddEditSubUser", vm);
        }

        /// <summary>
        /// Creates or updates the Master employee, then applies an explicit agency-role assignment change.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSubUser(SubUserViewModel model, bool saveAndExit = true)
        {
            if (!TryGetCaller(out var agencyId, out var actorUserId))
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            if (model.IsEditMode)
            {
                if (string.IsNullOrWhiteSpace(model.Password) && string.IsNullOrWhiteSpace(model.ConfirmPassword))
                {
                    ModelState.Remove(nameof(model.Password));
                    ModelState.Remove(nameof(model.ConfirmPassword));
                }
            }

            if (model.Role < (int)Roles.Agent)
                ModelState.AddModelError(nameof(SubUserViewModel.Role), "Invalid role selection.");

            if (!ModelState.IsValid)
            {
                await PopulateAssignmentFormAsync(model, model.IsEditMode ? model.UserId : null, preservePostedSelection: true);
                ViewBag.RoleSelectList = BuildRoleSelectList();
                return View("AddEditSubUser", model);
            }

            var dto = new SubUserUpsertDto
            {
                UserId = model.UserId,
                UserName = model.UserName,
                Role = model.Role,
                FirstName = model.FirstName,
                MiddleName = model.MiddleName,
                LastName = model.LastName,
                Email = model.Email,
                Password = model.Password,
                IsActive = model.IsActive
            };

            if (model.IsEditMode)
                return await SaveEditedEmployeeAsync(model, dto, agencyId, actorUserId, saveAndExit);

            return await SaveNewEmployeeAsync(model, dto, agencyId, actorUserId, saveAndExit);
        }

        /// <summary>
        /// Soft-deletes the Master employee, then removes the tenant assignment.
        /// </summary>
        [HttpDelete]
        public async Task<IActionResult> Delete(int id)
        {
            if (!TryGetCaller(out var agencyId, out var actorUserId) || id <= 0)
                return Json(new { success = false, message = Constants.AgencyUserRoles.InvalidAssignmentTarget });

            var ok = await _subUsersService.SoftDeleteSubUserAsync(id, agencyId);
            if (!ok)
                return Json(new { success = false, message = Constants.AlertMessages.MsgNoRecords });

            _permissionResolver.Invalidate(agencyId, id);
            await _permissionCacheInvalidator.AfterEmployeeCommittedAsync(agencyId, id, previousAssignment: null);

            try
            {
                var cleanup = await _assignmentService.CleanupDeletedEmployeeAsync(agencyId, actorUserId, id);
                if (!cleanup.Succeeded)
                {
                    _logger.LogWarning("Employee {UserId} was deleted but the agency role assignment cleanup did not complete.", id);
                    return Json(new
                    {
                        success = false,
                        employeeDeleted = true,
                        message = Constants.AgencyUserRoles.DeleteCleanupFailure
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Employee {UserId} was deleted but tenant assignment cleanup failed.", id);
                return Json(new
                {
                    success = false,
                    employeeDeleted = true,
                    message = Constants.AgencyUserRoles.DeleteCleanupFailure
                });
            }

            return Json(new { success = true });
        }

        /// <summary>
        /// Retries tenant assignment cleanup after a deleted employee mapping was left behind.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RetryAssignmentCleanup(int id)
        {
            if (!TryGetCaller(out var agencyId, out var actorUserId) || id <= 0)
                return Json(new { success = false, message = Constants.AgencyUserRoles.InvalidAssignmentTarget });

            var cleanup = await _assignmentService.CleanupDeletedEmployeeAsync(agencyId, actorUserId, id);
            return Json(new { success = cleanup.Succeeded, message = cleanup.Succeeded ? null : Constants.AgencyUserRoles.DeleteCleanupFailure });
        }

        /// <summary>
        /// Activates or deactivates an employee. Assignments are retained.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActive(int id, bool isActive)
        {
            var agencyId = GetAgencyIdOrDefault();
            if (agencyId <= 0 || id <= 0)
                return Json(new { success = false });

            var existing = await _subUsersService.GetSubUserByIdAsync(id, agencyId);
            var ok = await _subUsersService.SetSubUserActiveAsync(id, agencyId, isActive);
            if (ok)
            {
                _permissionResolver.Invalidate(agencyId, id);
                await _permissionCacheInvalidator.AfterEmployeeCommittedAsync(agencyId, id, previousAssignment: null);
            }

            string? warning = null;
            if (ok && isActive && existing is { IsActive: false })
            {
                var assignment = await _assignmentService.GetFormAssignmentAsync(id);
                if (assignment.CurrentAssignment is { RoleIsActive: false })
                    warning = Constants.AgencyUserRoles.ReactivateInactiveRoleWarning;
            }

            return Json(new { success = ok, warning });
        }

        /// <summary>
        /// Opens the read-only employee permission preview for one Agent sub user of the signed-in agency.
        /// </summary>
        [HttpGet("SubUsers/ViewPermissions/{id:int}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> ViewPermissions(int id, CancellationToken cancellationToken)
        {
            if (!TryGetCaller(out var agencyId, out _))
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            if (id <= 0)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            try
            {
                var resolution = await _permissionResolver.ResolveAsync(agencyId, id, cancellationToken);
                if (!resolution.EmployeeFound || resolution.Permissions == null)
                {
                    SetTempDataForNoRecord();
                    return RedirectToAction(nameof(SubUsersList));
                }

                return View("ViewPermissions", BuildPreviewViewModel(resolution.Permissions));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Employee permission preview failed for agency {AgencyId} employee {UserId}.", agencyId, id);
                return View("ViewPermissions", new EmployeePermissionPreviewViewModel
                {
                    EmployeeUserId = id,
                    RetrievalFailed = true,
                    RetrievalFailureMessage = Constants.EmployeePermissions.RetrievalFailure
                });
            }
        }

        /// <summary>
        /// Opens employee permission customization for one Agent sub user of the signed-in agency.
        /// </summary>
        [HttpGet("SubUsers/CustomizePermissions/{id:int}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> CustomizePermissions(int id, CancellationToken cancellationToken)
        {
            if (!TryGetCaller(out var agencyId, out _))
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            if (id <= 0)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            try
            {
                var configuration = await _overrideService.GetEmployeeOverridesAsync(agencyId, id, cancellationToken);
                if (configuration == null)
                {
                    SetTempDataForNoRecord();
                    return RedirectToAction(nameof(SubUsersList));
                }

                return View("CustomizePermissions", BuildCustomizeViewModel(configuration));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Employee permission customization failed for agency {AgencyId} employee {UserId}.", agencyId, id);
                return View("CustomizePermissions", new EmployeePermissionCustomizeViewModel
                {
                    EmployeeUserId = id,
                    RetrievalFailed = true,
                    RetrievalFailureMessage = Constants.EmployeePermissionOverrides.RetrievalFailure
                });
            }
        }

        /// <summary>
        /// Saves the complete intended override snapshot for one employee.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePermissionOverrides(
            [FromBody] SaveEmployeePermissionOverridesRequest? request,
            CancellationToken cancellationToken)
        {
            if (!TryGetCaller(out var agencyId, out var actorUserId))
                return JsonOverrideSave(false, Constants.EmployeePermissionOverrides.InvalidTarget, StatusCodes.Status403Forbidden);

            if (request is null
                || request.EmployeeUserId <= 0
                || request.RoleId <= 0
                || request.OverrideRevision is null
                || request.Overrides is null
                || request.ExpectedOverrideCodes is null
                || request.RestoredToInherit is null
                || !TryDecodeRowVersion(request.AssignmentRowVersion, out var assignmentToken)
                || !TryDecodeRowVersion(request.RoleRowVersion, out var roleToken))
            {
                return JsonOverrideSave(false, Constants.EmployeePermissionOverrides.InvalidRequest, StatusCodes.Status400BadRequest);
            }

            if (!TryMapOverrideChanges(request.Overrides, out var changes))
                return JsonOverrideSave(false, Constants.EmployeePermissionOverrides.InvalidSelection, StatusCodes.Status400BadRequest);

            var result = await _overrideService.SaveEmployeeOverridesAsync(
                agencyId,
                actorUserId,
                new SaveEmployeePermissionOverridesDto
                {
                    EmployeeUserId = request.EmployeeUserId,
                    RoleId = request.RoleId,
                    AssignmentRowVersion = assignmentToken!,
                    RoleRowVersion = roleToken!,
                    OverrideRevision = request.OverrideRevision.Value,
                    CatalogueVersion = request.CatalogueVersion,
                    Overrides = changes,
                    OriginalOverrideCodes = request.ExpectedOverrideCodes,
                    RestoredToInherit = request.RestoredToInherit,
                    ConfirmResetAll = request.ConfirmResetAll,
                    ActorUserId = actorUserId
                },
                cancellationToken);

            return MapOverrideSaveResult(result);
        }

        /// <summary>
        /// Removes every stored override after an explicit reset confirmation.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPermissionOverrides(
            [FromBody] SaveEmployeePermissionOverridesRequest? request,
            CancellationToken cancellationToken)
        {
            if (!TryGetCaller(out var agencyId, out var actorUserId))
                return JsonOverrideSave(false, Constants.EmployeePermissionOverrides.InvalidTarget, StatusCodes.Status403Forbidden);

            if (request is null
                || request.EmployeeUserId <= 0
                || request.RoleId <= 0
                || request.OverrideRevision is null
                || !request.ConfirmResetAll
                || !TryDecodeRowVersion(request.AssignmentRowVersion, out var assignmentToken)
                || !TryDecodeRowVersion(request.RoleRowVersion, out var roleToken))
            {
                return JsonOverrideSave(false, Constants.EmployeePermissionOverrides.InvalidRequest, StatusCodes.Status400BadRequest);
            }

            var result = await _overrideService.ResetEmployeeOverridesAsync(
                agencyId,
                actorUserId,
                new SaveEmployeePermissionOverridesDto
                {
                    EmployeeUserId = request.EmployeeUserId,
                    RoleId = request.RoleId,
                    AssignmentRowVersion = assignmentToken!,
                    RoleRowVersion = roleToken!,
                    OverrideRevision = request.OverrideRevision.Value,
                    CatalogueVersion = request.CatalogueVersion,
                    ConfirmResetAll = true,
                    ActorUserId = actorUserId
                },
                cancellationToken);

            return MapOverrideSaveResult(result);
        }

        /// <summary>
        /// Remote username uniqueness check used by the Add and Edit forms.
        /// </summary>
        [AcceptVerbs("Get", "Post")]
        public async Task<IActionResult> IsUserNameAvailable(string? userName, int userId = 0)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return Json(true);

            var original = HttpContext.Session.GetString(SessionOriginalUsername) ?? string.Empty;
            var trimmed = userName.Trim();

            if (userId > 0 && string.Equals(original, trimmed, StringComparison.Ordinal))
                return Json(true);

            var exists = await _subUsersService.IsUsernameExistsAsync(trimmed, userId > 0 ? userId : null);
            return Json(exists ? "This username is already in use." : (object)true);
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Creates the Master employee, then writes an optional assignment against the generated UserId.
        /// </summary>
        private async Task<IActionResult> SaveNewEmployeeAsync(
            SubUserViewModel model,
            SubUserUpsertDto dto,
            int agencyId,
            int actorUserId,
            bool saveAndExit)
        {
            if (model.AssignedRoleId is > 0)
            {
                var available = await _assignmentService.GetFormAssignmentAsync(null);
                if (available.AvailableRoles.All(role => role.RoleId != model.AssignedRoleId.Value))
                {
                    ModelState.AddModelError(nameof(model.AssignedRoleId), Constants.AgencyUserRoles.InvalidAssignedRole);
                    await PopulateAssignmentFormAsync(model, userId: null, preservePostedSelection: true);
                    ViewBag.RoleSelectList = BuildRoleSelectList();
                    return View("AddEditSubUser", model);
                }
            }

            var (success, message, createdUserId) = await _subUsersService.CreateSubUserAsync(dto, agencyId);
            if (!success || createdUserId is not > 0)
            {
                TempData["RowsAffected"] = 0;
                TempData["Message"] = message;
                await PopulateAssignmentFormAsync(model, userId: null, preservePostedSelection: true);
                ViewBag.RoleSelectList = BuildRoleSelectList();
                return View("AddEditSubUser", model);
            }

            if (model.AssignedRoleId is > 0)
            {
                var assignment = await _assignmentService.AssignForEmployeeAsync(
                    agencyId,
                    actorUserId,
                    new AgencyUserRoleAssignmentDto
                    {
                        UserId = createdUserId.Value,
                        RoleId = model.AssignedRoleId.Value,
                        ActorUserId = actorUserId,
                        OriginallyAssigned = false
                    });

                if (!assignment.Succeeded)
                {
                    TempData["RowsAffected"] = 0;
                    TempData["Message"] = Constants.AgencyUserRoles.PartialCreateAssignmentFailure;
                    return RedirectToAction(nameof(AddEditSubUser), new { id = createdUserId.Value });
                }
            }

            TempData["RowsAffected"] = 1;
            TempData["Message"] = Constants.SuccessMessages.MsgInsertSuccess;
            if (saveAndExit)
                return RedirectToAction(nameof(SubUsersList));

            return RedirectToAction(nameof(AddEditSubUser));
        }

        /// <summary>
        /// Updates Master employee details, then applies keep, assign, replace, or remove for the agency role.
        /// </summary>
        private async Task<IActionResult> SaveEditedEmployeeAsync(
            SubUserViewModel model,
            SubUserUpsertDto dto,
            int agencyId,
            int actorUserId,
            bool saveAndExit)
        {
            var existing = await _subUsersService.GetSubUserByIdAsync(model.UserId, agencyId);
            if (existing == null)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(SubUsersList));
            }

            var wasInactive = !existing.IsActive;
            var (success, message) = await _subUsersService.UpdateSubUserAsync(dto, agencyId);
            if (!success)
            {
                TempData["RowsAffected"] = 0;
                TempData["Message"] = message;
                await PopulateAssignmentFormAsync(model, model.UserId, preservePostedSelection: true);
                ViewBag.RoleSelectList = BuildRoleSelectList();
                return View("AddEditSubUser", model);
            }

            var assignmentResult = await ApplyEditedAssignmentAsync(model, agencyId, actorUserId);
            if (assignmentResult != null && !assignmentResult.Succeeded)
            {
                TempData["RowsAffected"] = 0;
                TempData["Message"] = assignmentResult.Status == AgencyUserRoleAssignmentStatus.ConcurrencyConflict
                    ? Constants.AgencyUserRoles.AssignmentConcurrencyConflict
                    : Constants.AgencyUserRoles.PartialAssignmentFailure;
                return RedirectToAction(nameof(AddEditSubUser), new { id = model.UserId });
            }

            TempData["RowsAffected"] = 1;
            TempData["Message"] = Constants.SuccessMessages.MsgUpdateSuccess;
            if (wasInactive && model.IsActive)
            {
                var current = await _assignmentService.GetFormAssignmentAsync(model.UserId);
                if (current.CurrentAssignment is { RoleIsActive: false })
                    TempData["Message"] = Constants.AgencyUserRoles.ReactivateInactiveRoleWarning;
            }

            if (saveAndExit)
                return RedirectToAction(nameof(SubUsersList));

            return RedirectToAction(nameof(AddEditSubUser), new { id = model.UserId });
        }

        /// <summary>
        /// Compares the posted role with the form's original mapping. Missing controls keep the current assignment.
        /// Replacement and removal use the posted assignment token and override revision.
        /// </summary>
        private async Task<AgencyUserRoleAssignmentResult?> ApplyEditedAssignmentAsync(
            SubUserViewModel model,
            int agencyId,
            int actorUserId)
        {
            if (!Request.Form.ContainsKey(nameof(model.AssignedRoleId)))
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.Unchanged, model.UserId);

            var postedRoleId = model.AssignedRoleId is > 0 ? model.AssignedRoleId : null;
            var originalRoleId = model.OriginallyAssigned && model.OriginalAssignedRoleId is > 0
                ? model.OriginalAssignedRoleId
                : null;
            var originalToken = TryDecodeRowVersion(model.AssignmentRowVersion);

            if (postedRoleId == originalRoleId)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.Unchanged, model.UserId);

            if (postedRoleId is null && originalRoleId is null)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.Unchanged, model.UserId);

            if (model.OriginallyAssigned && model.OverrideRevision is null)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, model.UserId);

            if (postedRoleId is null && originalRoleId is > 0)
            {
                return await _assignmentService.RemoveForEmployeeAsync(
                    agencyId,
                    actorUserId,
                    model.UserId,
                    originalToken,
                    originallyAssigned: model.OriginallyAssigned);
            }

            return await _assignmentService.AssignForEmployeeAsync(
                agencyId,
                actorUserId,
                new AgencyUserRoleAssignmentDto
                {
                    UserId = model.UserId,
                    RoleId = postedRoleId!.Value,
                    ActorUserId = actorUserId,
                    OriginalRowVersion = originalToken,
                    OriginallyAssigned = model.OriginallyAssigned,
                    OriginalOverrideRevision = model.OverrideRevision,
                    ClearOverrides = model.ClearOverrides,
                    RetainedOverrideCodes = ParseRetainedOverrideCodes(model.RetainedOverrideCodes)
                });
        }

        /// <summary>
        /// Fills available roles and the current assignment without trusting browser eligibility fields.
        /// </summary>
        private async Task PopulateAssignmentFormAsync(SubUserViewModel model, int? userId, bool preservePostedSelection = false)
        {
            try
            {
                var form = await _assignmentService.GetFormAssignmentAsync(userId);
                var items = form.AvailableRoles
                    .Select(role => new SelectListItem
                    {
                        Value = role.RoleId.ToString(),
                        Text = role.RoleName,
                        Selected = preservePostedSelection
                            ? model.AssignedRoleId == role.RoleId
                            : form.CurrentAssignment?.RoleId == role.RoleId
                    })
                    .ToList();

                if (form.CurrentAssignment != null
                    && items.All(item => item.Value != form.CurrentAssignment.RoleId.ToString()))
                {
                    items.Insert(0, new SelectListItem
                    {
                        Value = form.CurrentAssignment.RoleId.ToString(),
                        Text = form.CurrentAssignment.RoleName + Constants.SubUserMapping.InactiveLabelSuffix,
                        Selected = preservePostedSelection
                            ? model.AssignedRoleId == form.CurrentAssignment.RoleId
                            : true
                    });
                }

                model.AvailableRoles = items;
                model.AssignmentLookupFailed = false;
                if (!preservePostedSelection)
                {
                    model.AssignedRoleId = form.CurrentAssignment?.RoleId;
                    model.AssignedRoleName = form.CurrentAssignment?.RoleName;
                    model.AssignedRoleIsActive = form.CurrentAssignment?.RoleIsActive ?? true;
                    model.OriginallyAssigned = form.CurrentAssignment != null;
                    model.OriginalAssignedRoleId = form.CurrentAssignment?.RoleId;
                    model.AssignmentRowVersion = form.CurrentAssignment == null
                        ? null
                        : Convert.ToBase64String(form.CurrentAssignment.RowVersion);
                    model.OverrideRevision = form.CurrentAssignment?.OverrideRevision;
                    if (userId is > 0)
                    {
                        model.OverrideCount = await _overrideService.CountOverridesAsync(userId.Value);
                        var stored = await _overrideService.GetEmployeeOverridesAsync(
                            GetAgencyIdOrDefault(),
                            userId.Value);
                        model.StoredOverrideSummaries = stored?.Overrides
                            .Select(item => item.PermissionCode + ":" + item.State)
                            .ToArray() ?? [];
                    }
                }
                else if (form.CurrentAssignment != null)
                {
                    model.AssignedRoleName = form.CurrentAssignment.RoleName;
                    model.AssignedRoleIsActive = form.CurrentAssignment.RoleIsActive;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Assigned role lookup failed for employee {UserId}.", userId);
                model.AssignmentLookupFailed = true;
                model.AvailableRoles = [];
            }
        }

        /// <summary>
        /// Builds the preview ViewModel from the resolver result and catalogue display metadata.
        /// </summary>
        private static EmployeePermissionPreviewViewModel BuildPreviewViewModel(EmployeeEffectivePermissions permissions)
        {
            var detailsByCode = permissions.PermissionDetails.ToDictionary(
                detail => detail.PermissionCode,
                StringComparer.OrdinalIgnoreCase);

            var modules = PermissionCatalog.Modules
                .Select(module => new PermissionModuleViewModel
                {
                    ModuleKey = module.ModuleKey,
                    DisplayName = module.DisplayName,
                    Description = module.Description,
                    IconClass = module.IconClass,
                    GroupKey = module.GroupKey,
                    GroupDisplayName = module.GroupDisplayName,
                    StandardPermissions = module.Permissions
                        .Where(permission => permission.Category == PermissionCategory.Standard)
                        .Select(permission => MapPreviewPermission(permission, detailsByCode))
                        .ToArray(),
                    AdvancedPermissions = module.Permissions
                        .Where(permission => permission.Category == PermissionCategory.Advanced)
                        .Select(permission => MapPreviewPermission(permission, detailsByCode))
                        .ToArray()
                })
                .ToArray();

            var accessibleModuleCount = modules.Count(module =>
                module.StandardPermissions.Any(permission => permission.IsEffective)
                || module.AdvancedPermissions.Any(permission => permission.IsEffective));

            var permissionSource = permissions.EffectivePermissions.Count > 0
                || permissions.ConfiguredRolePermissions.Count > 0
                ? Constants.EmployeePermissions.InheritedFromRole
                : Constants.EmployeePermissions.NoPermissionSource;

            if (permissions.ResolutionStatus == EmployeePermissionResolutionStatus.Unassigned)
                permissionSource = Constants.EmployeePermissions.NoPermissionSource;

            return new EmployeePermissionPreviewViewModel
            {
                EmployeeUserId = permissions.UserId,
                EmployeeDisplayName = permissions.EmployeeDisplayName,
                Username = permissions.Username,
                EmployeeIsActive = permissions.EmployeeIsActive,
                AssignedRoleId = permissions.AssignedRoleId,
                AssignedRoleName = permissions.AssignedRoleName,
                AssignedRoleIsActive = permissions.AssignedRoleIsActive,
                HasManageableRole = permissions.HasManageableRole,
                ResolutionStatus = permissions.ResolutionStatus,
                PermissionSource = permissionSource,
                TotalPermissions = PermissionCatalog.AllPermissions.Count,
                ConfiguredPermissionCount = permissions.ConfiguredRolePermissions.Count,
                ExplicitAllowCount = permissions.ExplicitAllowPermissions.Count,
                ExplicitDenyCount = permissions.ExplicitDenyPermissions.Count,
                InheritedCount = permissions.PermissionDetails.Count(detail => detail.OverrideState == InsuranceSys.Domain.Enums.EmployeePermissionOverrideState.Inherit),
                CanCustomize = permissions.EmployeeIsActive && permissions.AssignedRoleIsActive && permissions.AssignedRoleId is > 0,
                EffectivePermissionCount = permissions.EffectivePermissions.Count,
                UnavailablePermissionCount = PermissionCatalog.AllPermissions.Count - permissions.EffectivePermissions.Count,
                AccessibleModuleCount = accessibleModuleCount,
                TotalModuleCount = PermissionCatalog.Modules.Count,
                ConfigurationWarnings = permissions.ResolutionWarnings,
                PermissionMatrix = new RolePermissionViewModel
                {
                    RoleId = permissions.AssignedRoleId ?? 0,
                    RoleName = permissions.AssignedRoleName,
                    IsActive = permissions.AssignedRoleIsActive,
                    TotalModules = PermissionCatalog.Modules.Count,
                    TotalPermissions = PermissionCatalog.AllPermissions.Count,
                    SelectedCount = permissions.EffectivePermissions.Count,
                    StandardActions = PermissionCatalog.StandardActions,
                    Modules = modules,
                    HasDependencyInconsistencies = permissions.PermissionDetails.Any(detail => detail.MissingPrerequisites.Count > 0),
                    DependencyMetadataJson = "{}",
                    IsReadOnly = true
                }
            };
        }

        /// <summary>
        /// Copies catalogue display metadata and calculated preview state onto one matrix item.
        /// </summary>
        private static PermissionItemViewModel MapPreviewPermission(
            PermissionDefinition permission,
            IReadOnlyDictionary<string, EmployeePermissionDetail> detailsByCode)
        {
            detailsByCode.TryGetValue(permission.Code, out var detail);
            var availability = detail?.Availability ?? EmployeePermissionAvailability.NotGranted;
            return new PermissionItemViewModel
            {
                Code = permission.Code,
                DisplayName = permission.DisplayName,
                Description = permission.Description,
                Action = permission.Action,
                Category = permission.Category,
                DisplayOrder = permission.DisplayOrder,
                IsSelected = detail?.IsEffective ?? false,
                DependencyDescription = PermissionDependencyResolver.DescribePrerequisites(permission.Code),
                HasMissingDependencies = detail?.MissingPrerequisites.Count > 0,
                IsGrantedByRole = detail?.IsGrantedByRole ?? false,
                IsEffective = detail?.IsEffective ?? false,
                PreviewStatus = availability switch
                {
                    EmployeePermissionAvailability.Granted => "granted",
                    EmployeePermissionAvailability.Unavailable => "unavailable",
                    _ => "not-granted"
                },
                PreviewExplanation = detail?.Explanation ?? string.Empty,
                OverrideState = detail?.OverrideState.ToString() ?? "Inherit",
                PermissionSource = detail?.PermissionSource ?? string.Empty
            };
        }

        /// <summary>
        /// Builds the customization ViewModel from the loaded configuration and catalogue metadata.
        /// </summary>
        private static EmployeePermissionCustomizeViewModel BuildCustomizeViewModel(EmployeePermissionConfigurationDto configuration)
        {
            var detailsByCode = configuration.Permissions.PermissionDetails.ToDictionary(
                detail => detail.PermissionCode,
                StringComparer.OrdinalIgnoreCase);

            var modules = PermissionCatalog.Modules
                .Select(module => new EmployeePermissionCustomizeModuleViewModel
                {
                    ModuleKey = module.ModuleKey,
                    DisplayName = module.DisplayName,
                    Permissions = module.Permissions
                        .Select(permission =>
                        {
                            detailsByCode.TryGetValue(permission.Code, out var detail);
                            return new EmployeePermissionCustomizeItemViewModel
                            {
                                Code = permission.Code,
                                DisplayName = permission.DisplayName,
                                Description = permission.Description,
                                ModuleKey = module.ModuleKey,
                                ModuleName = module.DisplayName,
                                IsGrantedByRole = detail?.IsGrantedByRole ?? false,
                                OverrideState = (detail?.OverrideState ?? InsuranceSys.Domain.Enums.EmployeePermissionOverrideState.Inherit).ToString(),
                                IsEffective = detail?.IsEffective ?? false,
                                PermissionSource = detail?.PermissionSource ?? string.Empty,
                                Explanation = detail?.Explanation ?? string.Empty,
                                IsUnavailable = detail?.Availability == EmployeePermissionAvailability.Unavailable
                            };
                        })
                        .ToArray()
                })
                .ToArray();

            var metadata = new
            {
                requiredPermissions = PermissionDependencyResolver.GetRequiredPermissionMap(),
                permissions = PermissionCatalog.AllPermissions.ToDictionary(
                    permission => permission.Code,
                    permission => new
                    {
                        displayName = permission.DisplayName,
                        moduleKey = permission.ModuleKey,
                        moduleName = PermissionCatalog.TryGetModule(permission.ModuleKey, out var module) ? module.DisplayName : permission.ModuleKey
                    },
                    StringComparer.OrdinalIgnoreCase)
            };

            return new EmployeePermissionCustomizeViewModel
            {
                EmployeeUserId = configuration.UserId,
                EmployeeDisplayName = configuration.EmployeeDisplayName,
                Username = configuration.Username,
                EmployeeIsActive = configuration.EmployeeIsActive,
                AssignedRoleId = configuration.AssignedRoleId ?? 0,
                AssignedRoleName = configuration.AssignedRoleName,
                AssignedRoleIsActive = configuration.AssignedRoleIsActive,
                CanEdit = configuration.CanEdit,
                CanReset = configuration.CanReset,
                AssignmentRowVersion = configuration.AssignmentRowVersion.Length == 0
                    ? string.Empty
                    : Convert.ToBase64String(configuration.AssignmentRowVersion),
                RoleRowVersion = configuration.RoleRowVersion.Length == 0
                    ? string.Empty
                    : Convert.ToBase64String(configuration.RoleRowVersion),
                OverrideRevision = configuration.OverrideRevision,
                CatalogueVersion = configuration.CatalogueVersion,
                OriginalOverrideCodes = configuration.Overrides
                    .Where(item => !item.IsObsolete)
                    .Select(item => item.PermissionCode)
                    .ToArray(),
                ObsoleteOverrideCodes = configuration.Permissions.ObsoleteOverrideCodes,
                ConfigurationWarnings = configuration.Permissions.ResolutionWarnings,
                TotalPermissions = PermissionCatalog.AllPermissions.Count,
                InheritedCount = configuration.Permissions.PermissionDetails.Count(detail =>
                    detail.OverrideState == InsuranceSys.Domain.Enums.EmployeePermissionOverrideState.Inherit),
                ExplicitAllowCount = configuration.Permissions.ExplicitAllowPermissions.Count,
                ExplicitDenyCount = configuration.Permissions.ExplicitDenyPermissions.Count,
                EffectivePermissionCount = configuration.Permissions.EffectivePermissions.Count,
                Modules = modules,
                DependencyMetadataJson = System.Text.Json.JsonSerializer.Serialize(metadata)
            };
        }

        /// <summary>Maps posted Allow and Deny items. Inherit is omitted from the explicit set.</summary>
        private static bool TryMapOverrideChanges(
            IReadOnlyList<SaveEmployeePermissionOverrideItemRequest> items,
            out List<EmployeePermissionOverrideChangeDto> changes)
        {
            changes = [];
            foreach (var item in items)
            {
                if (!Enum.TryParse<InsuranceSys.Domain.Enums.EmployeePermissionOverrideState>(item.State, ignoreCase: true, out var state)
                    || state is not (InsuranceSys.Domain.Enums.EmployeePermissionOverrideState.Allow or InsuranceSys.Domain.Enums.EmployeePermissionOverrideState.Deny))
                {
                    return false;
                }

                changes.Add(new EmployeePermissionOverrideChangeDto
                {
                    PermissionCode = item.PermissionCode,
                    State = state
                });
            }

            return true;
        }

        /// <summary>Returns a safe JSON result for an override save or reset.</summary>
        private IActionResult MapOverrideSaveResult(EmployeePermissionOverrideResult result)
        {
            if (result.Succeeded)
            {
                return Json(new
                {
                    success = true,
                    message = result.Message,
                    overrideRevision = result.OverrideRevision,
                    assignmentRowVersion = result.AssignmentRowVersion.Length == 0 ? null : Convert.ToBase64String(result.AssignmentRowVersion),
                    roleRowVersion = result.RoleRowVersion.Length == 0 ? null : Convert.ToBase64String(result.RoleRowVersion),
                    allowedCount = result.AllowedCount,
                    deniedCount = result.DeniedCount,
                    inheritedCount = result.InheritedCount,
                    originalOverrideCodes = result.Permissions?.PermissionDetails
                        .Where(detail => detail.OverrideState != InsuranceSys.Domain.Enums.EmployeePermissionOverrideState.Inherit)
                        .Select(detail => detail.PermissionCode)
                        .ToArray() ?? [],
                    permissions = result.Permissions?.PermissionDetails.Select(detail => new
                    {
                        permissionCode = detail.PermissionCode,
                        overrideState = detail.OverrideState.ToString(),
                        isGrantedByRole = detail.IsGrantedByRole,
                        isEffective = detail.IsEffective,
                        permissionSource = detail.PermissionSource,
                        explanation = detail.Explanation,
                        isUnavailable = detail.Availability == EmployeePermissionAvailability.Unavailable
                    })
                });
            }

            var statusCode = result.Status is EmployeePermissionOverrideStatus.StaleAssignment
                or EmployeePermissionOverrideStatus.StaleRole
                or EmployeePermissionOverrideStatus.StaleOverride
                or EmployeePermissionOverrideStatus.StaleCatalogue
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status400BadRequest;

            return JsonOverrideSave(false, result.Message ?? Constants.EmployeePermissionOverrides.SaveFailure, statusCode);
        }

        private IActionResult JsonOverrideSave(bool success, string message, int statusCode)
        {
            Response.StatusCode = statusCode;
            return Json(new { success, message });
        }

        private static IReadOnlyList<string> ParseRetainedOverrideCodes(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return [];

            return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static bool TryDecodeRowVersion(string? value, out byte[]? rowVersion)
        {
            rowVersion = TryDecodeRowVersion(value);
            return rowVersion is { Length: Constants.AgencyRoles.RowVersionLength };
        }

        /// <summary>
        /// Reads the signed-in agency and AgencyUsers.UserId.
        /// </summary>
        private bool TryGetCaller(out int agencyId, out int userId)
        {
            agencyId = User.GetAgencyId() ?? 0;
            userId = User.GetCreatorAgencyUserId() ?? 0;
            return agencyId > 0 && userId > 0;
        }

        private int GetAgencyIdOrDefault()
        {
            var claim = User.FindFirstValue("AgencyId");
            return int.TryParse(claim, out var id) ? id : 0;
        }

        private static List<SelectListItem> BuildRoleSelectList()
        {
            var roles = Enum.GetValues(typeof(Roles))
                .Cast<Roles>()
                .Select(r => new { Value = (int)r, Name = r.ToString() })
                .Where(x => x.Value >= (int)Roles.Agent)
                .OrderBy(x => x.Value)
                .ToList();

            return roles.Select(x => new SelectListItem
            {
                Value = x.Value.ToString(),
                Text = x.Name
            }).ToList();
        }

        private void SetTempDataForNoRecord()
        {
            TempData["RowsAffected"] = 0;
            TempData["Message"] = Constants.AlertMessages.MsgNoRecords;
        }

        /// <summary>Decodes a posted Base64 assignment token. A missing token is allowed only for an unassigned employee.</summary>
        private static byte[]? TryDecodeRowVersion(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            try
            {
                var bytes = Convert.FromBase64String(value);
                return bytes.Length == Constants.AgencyRoles.RowVersionLength ? bytes : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }
        #endregion
    }
}
