using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using Insurancesys.web.Models.Common;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers
{
    /// <summary>
    /// AgencyAdmin listing, create, edit, clone, activation, deactivation, soft delete, and permission grants of agency-defined roles.
    /// </summary>
    [Authorize(Roles = "AgencyAdmin", AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public class AgencyRoleController : Controller
    {
        private readonly IAgencyRoleService _agencyRoleService;
        private readonly IAgencyRolePermissionService _agencyRolePermissionService;
        private readonly IAgencyUserRoleAssignmentService _assignmentService;
        private readonly IAgencyUserRoleService _agencyUserRoleService;

        /// <summary>
        /// Creates the controller with the tenant role, role-permission, and employee assignment services.
        /// </summary>
        public AgencyRoleController(
            IAgencyRoleService agencyRoleService,
            IAgencyRolePermissionService agencyRolePermissionService,
            IAgencyUserRoleAssignmentService assignmentService,
            IAgencyUserRoleService agencyUserRoleService)
        {
            _agencyRoleService = agencyRoleService;
            _agencyRolePermissionService = agencyRolePermissionService;
            _assignmentService = assignmentService;
            _agencyUserRoleService = agencyUserRoleService;
        }

        #region Public API Endpoints
        /// <summary>
        /// Renders the Roles listing page. Rows are loaded later by the grid request.
        /// </summary>
        [Route("Roles")]
        [HttpGet]
        public IActionResult ListOfRoles()
        {
            return View();
        }

        /// <summary>
        /// Serves the server-side DataTables listing for agency roles.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> GetData()
        {
            var result = await DataTableHelper.BuildGridResponseAsync(Request, _agencyRoleService.GetAllAsync);
            EncodeListingRowVersions(result);
            await AttachAssignedEmployeeCountsAsync(result);
            return Json(result);
        }

        /// <summary>
        /// Opens an empty Add Role form, or the Edit Role form for a non-deleted role.
        /// </summary>
        [HttpGet("Roles/Add")]
        [HttpGet("Roles/Edit/{id:int}")]
        public async Task<IActionResult> AddEditRole(int id = 0)
        {
            if (!TryGetCaller(out _, out _))
                return Forbid();

            if (id <= 0)
            {
                return View(new AgencyRoleViewModel
                {
                    IsEditMode = false,
                    RoleName = string.Empty,
                    Description = string.Empty
                });
            }

            var entity = await _agencyRoleService.GetByIdAsync(id);
            if (entity == null)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(ListOfRoles));
            }

            return View(new AgencyRoleViewModel
            {
                RoleId = entity.RoleId,
                RoleName = entity.RoleName,
                Description = entity.Description,
                RowVersion = entity.RowVersion,
                IsEditMode = true
            });
        }

        /// <summary>
        /// Creates or updates a role after server-side validation, uniqueness, and concurrency checks.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveRole(AgencyRoleViewModel model)
        {
            if (!TryGetCaller(out _, out var userId))
                return Forbid();

            NormalizePostedValues(model);

            var isUpdate = model.IsEditMode || model.RoleId > 0;
            if (isUpdate && model.RoleId <= 0)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(ListOfRoles));
            }

            if (isUpdate)
            {
                var existing = await _agencyRoleService.GetByIdAsync(model.RoleId);
                if (existing == null)
                {
                    SetTempDataForNoRecord();
                    return RedirectToAction(nameof(ListOfRoles));
                }

                model.IsEditMode = true;
            }

            if (!ModelState.IsValid)
                return View("AddEditRole", model);

            if (!await _agencyRoleService.IsRoleNameAvailableAsync(model.RoleName, isUpdate ? model.RoleId : null))
            {
                ModelState.AddModelError(nameof(model.RoleName), Constants.AgencyRoles.RoleNameDuplicate);
                return View("AddEditRole", model);
            }

            var dto = new AgencyRoleUpsertDto
            {
                RoleId = model.RoleId,
                RoleName = model.RoleName,
                Description = model.Description,
                RowVersion = model.RowVersion,
                ActorUserId = userId
            };

            var result = isUpdate
                ? await _agencyRoleService.UpdateAsync(dto)
                : await _agencyRoleService.CreateAsync(dto);

            return MapSaveResult(model, result, isUpdate);
        }

        /// <summary>
        /// Remote uniqueness check for Role Name. Soft-deleted names are available. The current role is excluded.
        /// </summary>
        [AcceptVerbs("Get", "Post")]
        public async Task<IActionResult> IsRoleNameAvailable(string? roleName, int roleId = 0)
        {
            if (!TryGetCaller(out _, out _))
                return Json(Constants.AgencyRoles.CallerMissing);

            if (string.IsNullOrWhiteSpace(roleName))
                return Json(true);

            var available = await _agencyRoleService.IsRoleNameAvailableAsync(roleName, roleId > 0 ? roleId : null);
            return Json(available ? true : Constants.AgencyRoles.RoleNameDuplicate);
        }

        /// <summary>
        /// Activates or deactivates a non-deleted role from the listing. The target status must be supplied explicitly.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActive(AgencyRoleSetActiveRequest request)
        {
            if (!TryGetCaller(out _, out var userId))
                return Forbid();

            if (request.RoleId <= 0 || request.IsActive is null || !TryDecodeRowVersion(request.RowVersion, out var rowVersion))
                return JsonLifecycle(false, Constants.AgencyRoles.InvalidLifecycleToken);

            var result = await _agencyRoleService.SetActiveAsync(
                request.RoleId,
                request.IsActive.Value,
                rowVersion,
                userId);

            return MapLifecycleResult(result, request.IsActive.Value, isDelete: false);
        }

        /// <summary>
        /// Soft-deletes a non-deleted role from the listing. The historical row stays in the tenant database.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(AgencyRoleDeleteRequest request)
        {
            if (!TryGetCaller(out var agencyId, out var userId))
                return Forbid();

            if (request.RoleId <= 0 || !TryDecodeRowVersion(request.RowVersion, out var rowVersion))
                return JsonLifecycle(false, Constants.AgencyRoles.InvalidLifecycleToken);

            await _assignmentService.ReconcileStaleMappingsAsync(agencyId, userId, request.RoleId);
            var result = await _agencyRoleService.SoftDeleteAsync(request.RoleId, rowVersion, userId);
            return MapLifecycleResult(result, requestedActive: null, isDelete: true);
        }

        /// <summary>
        /// Opens the permission matrix for a non-deleted role, including an inactive role.
        /// Previously granted catalogue permissions are selected. Agency id is taken from the signed-in principal.
        /// </summary>
        [HttpGet("Roles/ManagePermissions/{id:int}")]
        public async Task<IActionResult> ManagePermissions(int id)
        {
            if (!TryGetCaller(out _, out _))
                return Forbid();

            if (id <= 0)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(ListOfRoles));
            }

            var rolePermissions = await _agencyRolePermissionService.GetRolePermissionsAsync(id);
            if (rolePermissions == null)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(ListOfRoles));
            }

            return View(BuildPermissionMatrix(rolePermissions));
        }

        /// <summary>
        /// Saves the selected permission grants for one agency role.
        /// The administrator identity and tenant are taken from the signed-in principal.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePermissions([FromBody] SaveRolePermissionsRequest? request)
        {
            if (!TryGetCaller(out _, out var userId))
                return Forbid();

            if (request is null
                || request.RoleId <= 0
                || request.SelectedPermissionCodes is null
                || !TryDecodeRowVersion(request.RowVersion, out var rowVersion))
            {
                return JsonPermissionSave(
                    false,
                    Constants.AgencyRoles.PermissionSaveInvalidRequest,
                    StatusCodes.Status400BadRequest);
            }

            var result = await _agencyRolePermissionService.SaveRolePermissionsAsync(new SaveAgencyRolePermissionsDto
            {
                RoleId = request.RoleId,
                RowVersion = rowVersion,
                SelectedPermissionCodes = request.SelectedPermissionCodes,
                ConfirmRemoveAll = request.ConfirmRemoveAll,
                CatalogVersion = request.CatalogVersion,
                ActorUserId = userId
            });

            return MapPermissionSaveResult(result, request.RoleId);
        }

        /// <summary>
        /// Opens Clone Role for a non-deleted source role, including an inactive role.
        /// The new role name starts blank. The source role is not changed.
        /// </summary>
        [HttpGet("Roles/Clone/{id:int}")]
        public async Task<IActionResult> CloneRole(int id)
        {
            if (!TryGetCaller(out _, out _))
                return Forbid();

            if (id <= 0)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(ListOfRoles));
            }

            var source = await _agencyRolePermissionService.GetRoleForCloneAsync(id);
            if (source == null)
            {
                SetTempDataForNoRecord();
                return RedirectToAction(nameof(ListOfRoles));
            }

            var matrix = BuildPermissionMatrix(source);
            var hasObsoleteSourcePermissions = source.GrantedPermissionCodes.Any(code => !PermissionCatalog.Exists(code));

            return View(new CloneAgencyRoleViewModel
            {
                SourceRoleId = source.RoleId,
                SourceRoleName = source.RoleName,
                SourceRoleDescription = source.Description,
                SourceRoleIsActive = source.IsActive,
                SourceRoleRowVersion = Convert.ToBase64String(source.RowVersion),
                SourcePermissionCount = matrix.SelectedCount,
                HasObsoleteSourcePermissions = hasObsoleteSourcePermissions,
                RoleId = 0,
                NewRoleName = string.Empty,
                Description = source.Description,
                CatalogVersion = matrix.CatalogVersion,
                PermissionMatrix = matrix
            });
        }

        /// <summary>
        /// Creates a new active role and its selected permission grants from a source role.
        /// The administrator identity and tenant are taken from the signed-in principal.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloneRole([FromBody] CloneRoleRequest? request)
        {
            if (!TryGetCaller(out _, out var userId))
                return Forbid();

            if (request is null
                || request.SourceRoleId <= 0
                || request.SelectedPermissionCodes is null
                || !TryDecodeRowVersion(request.SourceRoleRowVersion, out var rowVersion))
            {
                return JsonCloneRole(
                    false,
                    Constants.AgencyRoles.CloneInvalidRequest,
                    StatusCodes.Status400BadRequest);
            }

            var result = await _agencyRolePermissionService.CloneRoleAsync(new CloneAgencyRoleDto
            {
                SourceRoleId = request.SourceRoleId,
                SourceRoleRowVersion = rowVersion,
                NewRoleName = request.NewRoleName ?? string.Empty,
                Description = request.Description,
                SelectedPermissionCodes = request.SelectedPermissionCodes,
                ConfirmCreateWithoutPermissions = request.ConfirmCreateWithoutPermissions,
                CatalogVersion = request.CatalogVersion,
                ActorUserId = userId
            });

            return MapCloneRoleResult(result, request.SourceRoleId);
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Reads the signed-in agency and AgencyUsers.UserId. Both must be present before tenant data is touched.
        /// </summary>
        private bool TryGetCaller(out int agencyId, out int userId)
        {
            agencyId = User.GetAgencyId() ?? 0;
            userId = User.GetCreatorAgencyUserId() ?? 0;
            return agencyId > 0 && userId > 0;
        }

        /// <summary>
        /// Trims posted name and description and stores a blank description as null.
        /// </summary>
        private static void NormalizePostedValues(AgencyRoleViewModel model)
        {
            model.RoleName = model.RoleName?.Trim() ?? string.Empty;
            model.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        }

        /// <summary>
        /// Maps a save result onto a redirect or a redisplayed form.
        /// </summary>
        private IActionResult MapSaveResult(AgencyRoleViewModel model, AgencyRoleSaveResult result, bool isUpdate)
        {
            switch (result.Status)
            {
                case AgencyRoleSaveStatus.Success:
                    TempData["RowsAffected"] = 1;
                    TempData["Message"] = isUpdate ? Constants.AgencyRoles.Updated : Constants.AgencyRoles.Created;
                    return RedirectToAction(nameof(ListOfRoles));

                case AgencyRoleSaveStatus.DuplicateName:
                    ModelState.AddModelError(nameof(model.RoleName), Constants.AgencyRoles.RoleNameDuplicate);
                    return View("AddEditRole", model);

                case AgencyRoleSaveStatus.ConcurrencyConflict:
                    ModelState.AddModelError(string.Empty, Constants.AgencyRoles.ConcurrencyConflict);
                    ViewBag.ReloadRoleUrl = Url.Action(nameof(AddEditRole), new { id = model.RoleId });
                    return View("AddEditRole", model);

                case AgencyRoleSaveStatus.InvalidRequest:
                    ModelState.AddModelError(string.Empty, Constants.AgencyRoles.InvalidConcurrencyToken);
                    if (isUpdate && model.RoleId > 0)
                        ViewBag.ReloadRoleUrl = Url.Action(nameof(AddEditRole), new { id = model.RoleId });
                    return View("AddEditRole", model);

                case AgencyRoleSaveStatus.NotFound:
                    SetTempDataForNoRecord();
                    return RedirectToAction(nameof(ListOfRoles));

                default:
                    TempData["RowsAffected"] = 0;
                    TempData["Message"] = isUpdate
                        ? Constants.ErrorMessages.MsgUpdateFailure
                        : Constants.ErrorMessages.MsgInsertFailure;
                    return View("AddEditRole", model);
            }
        }

        /// <summary>
        /// Sets the listing notification used when a role cannot be opened.
        /// </summary>
        private void SetTempDataForNoRecord()
        {
            TempData["RowsAffected"] = 0;
            TempData["Message"] = Constants.AlertMessages.MsgNoRecords;
        }

        /// <summary>
        /// Adds Assigned Employees for the current page in one grouped tenant query.
        /// </summary>
        private async Task AttachAssignedEmployeeCountsAsync(DataTableResponse result)
        {
            var roleIds = result.data
                .Select(row => row.TryGetValue("RoleId", out var value) && int.TryParse(Convert.ToString(value), out var roleId) ? roleId : 0)
                .Where(roleId => roleId > 0)
                .Distinct()
                .ToArray();

            IReadOnlyDictionary<int, int> counts = roleIds.Length == 0
                ? new Dictionary<int, int>()
                : await _agencyUserRoleService.GetAssignedCountsByRoleIdsAsync(roleIds);

            foreach (var row in result.data)
            {
                var roleId = row.TryGetValue("RoleId", out var value) && int.TryParse(Convert.ToString(value), out var parsed) ? parsed : 0;
                row["AssignedEmployees"] = roleId > 0 && counts.TryGetValue(roleId, out var count) ? count : 0;
            }
        }

        /// <summary>
        /// Converts listing rowversion bytes to Base64 so the grid can post the original token back.
        /// </summary>
        private static void EncodeListingRowVersions(DataTableResponse result)
        {
            foreach (var row in result.data)
            {
                if (!row.TryGetValue("RowVersion", out var value) || value is not byte[] bytes || bytes.Length == 0)
                    continue;

                row["RowVersion"] = Convert.ToBase64String(bytes);
            }
        }

        /// <summary>
        /// Decodes a listing Base64 rowversion and requires the SQL Server 8-byte length.
        /// </summary>
        private static bool TryDecodeRowVersion(string? value, out byte[] rowVersion)
        {
            rowVersion = [];
            if (string.IsNullOrWhiteSpace(value))
                return false;

            try
            {
                rowVersion = Convert.FromBase64String(value);
                return rowVersion.Length == Constants.AgencyRoles.RowVersionLength;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>
        /// Maps a listing lifecycle result onto the standardized AJAX payload.
        /// </summary>
        private IActionResult MapLifecycleResult(AgencyRoleSaveResult result, bool? requestedActive, bool isDelete)
        {
            switch (result.Status)
            {
                case AgencyRoleSaveStatus.Success:
                    var successMessage = isDelete
                        ? Constants.AgencyRoles.Deleted
                        : requestedActive == true
                            ? Constants.AgencyRoles.Activated
                            : Constants.AgencyRoles.Deactivated;
                    return JsonLifecycle(true, successMessage);

                case AgencyRoleSaveStatus.NotFound:
                    return JsonLifecycle(false, Constants.AgencyRoles.NotFound);

                case AgencyRoleSaveStatus.AlreadyDeleted:
                    return JsonLifecycle(false, Constants.AgencyRoles.AlreadyDeleted);

                case AgencyRoleSaveStatus.AlreadyActive:
                    return JsonLifecycle(false, Constants.AgencyRoles.AlreadyActive);

                case AgencyRoleSaveStatus.AlreadyInactive:
                    return JsonLifecycle(false, Constants.AgencyRoles.AlreadyInactive);

                case AgencyRoleSaveStatus.ConcurrencyConflict:
                    return JsonLifecycle(false, Constants.AgencyRoles.LifecycleConcurrencyConflict);

                case AgencyRoleSaveStatus.InvalidRequest:
                    return JsonLifecycle(false, Constants.AgencyRoles.InvalidLifecycleToken);

                case AgencyRoleSaveStatus.HasAssignedEmployees:
                    return JsonLifecycle(
                        false,
                        string.Format(Constants.AgencyRoles.DeleteBlockedByAssignments, result.AssignedEmployeeCount));

                default:
                    return JsonLifecycle(
                        false,
                        isDelete ? Constants.AgencyRoles.DeleteFailure : Constants.AgencyRoles.StatusUpdateFailure);
            }
        }

        /// <summary>
        /// Returns the listing AJAX contract used by activate, deactivate, and delete.
        /// </summary>
        private JsonResult JsonLifecycle(bool success, string message)
            => Json(new { success, message });

        /// <summary>
        /// Builds the matrix ViewModel from the selected role, its grants, and the in-code permission catalogue.
        /// Catalogue objects are copied into ViewModels and are not mutated.
        /// Obsolete stored codes are omitted from the selectable matrix.
        /// </summary>
        private static RolePermissionViewModel BuildPermissionMatrix(AgencyRolePermissionDto rolePermissions)
        {
            var grantedCodes = rolePermissions.GrantedPermissionCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var selectedCount = PermissionCatalog.AllPermissions.Count(permission => grantedCodes.Contains(permission.Code));
            var recognizedGranted = PermissionCatalog.AllPermissions
                .Where(permission => grantedCodes.Contains(permission.Code))
                .Select(permission => permission.Code)
                .ToArray();
            var dependencyResult = PermissionDependencyResolver.Validate(recognizedGranted);
            var inconsistentCodes = dependencyResult.Violations
                .Select(violation => violation.PermissionCode)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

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
                        .Select(permission => MapPermission(
                            permission,
                            grantedCodes.Contains(permission.Code),
                            inconsistentCodes.Contains(permission.Code)))
                        .ToArray(),
                    AdvancedPermissions = module.Permissions
                        .Where(permission => permission.Category == PermissionCategory.Advanced)
                        .Select(permission => MapPermission(
                            permission,
                            grantedCodes.Contains(permission.Code),
                            inconsistentCodes.Contains(permission.Code)))
                        .ToArray()
                })
                .ToArray();

            return new RolePermissionViewModel
            {
                RoleId = rolePermissions.RoleId,
                RoleName = rolePermissions.RoleName,
                Description = rolePermissions.Description,
                IsActive = rolePermissions.IsActive,
                RowVersion = Convert.ToBase64String(rolePermissions.RowVersion),
                CatalogVersion = PermissionCatalog.Version,
                TotalModules = PermissionCatalog.Modules.Count,
                TotalPermissions = PermissionCatalog.AllPermissions.Count,
                SelectedCount = selectedCount,
                StandardActions = PermissionCatalog.StandardActions,
                Modules = modules,
                HasDependencyInconsistencies = !dependencyResult.IsValid,
                DependencyMetadataJson = BuildDependencyMetadataJson()
            };
        }

        /// <summary>
        /// Copies immutable catalogue metadata onto a page ViewModel.
        /// </summary>
        private static PermissionItemViewModel MapPermission(
            PermissionDefinition permission,
            bool isSelected,
            bool hasMissingDependencies)
        {
            return new PermissionItemViewModel
            {
                Code = permission.Code,
                DisplayName = permission.DisplayName,
                Description = permission.Description,
                Action = permission.Action,
                Category = permission.Category,
                DisplayOrder = permission.DisplayOrder,
                IsSelected = isSelected,
                DependencyDescription = PermissionDependencyResolver.DescribePrerequisites(permission.Code),
                HasMissingDependencies = hasMissingDependencies
            };
        }

        /// <summary>
        /// Serializes catalogue dependency metadata for the permission matrix script.
        /// </summary>
        private static string BuildDependencyMetadataJson()
        {
            var payload = new
            {
                requiredPermissions = PermissionDependencyResolver.GetRequiredPermissionMap(),
                permissions = PermissionCatalog.AllPermissions.ToDictionary(
                    permission => permission.Code,
                    permission => new
                    {
                        displayName = permission.DisplayName,
                        description = permission.Description,
                        moduleKey = permission.ModuleKey,
                        action = permission.Action.ToString(),
                        category = permission.Category.ToString()
                    },
                    StringComparer.OrdinalIgnoreCase),
                modules = PermissionCatalog.Modules.ToDictionary(
                    module => module.ModuleKey,
                    module => module.DisplayName,
                    StringComparer.OrdinalIgnoreCase)
            };

            return System.Text.Json.JsonSerializer.Serialize(
                payload,
                new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                });
        }

        /// <summary>
        /// Maps a permission save result onto the standardized AJAX payload.
        /// </summary>
        private IActionResult MapPermissionSaveResult(RolePermissionSaveResult result, int roleId)
        {
            var reloadUrl = Url.Action(nameof(ManagePermissions), new { id = roleId });
            switch (result.Status)
            {
                case RolePermissionSaveStatus.Success:
                    return JsonPermissionSave(
                        true,
                        Constants.AgencyRoles.PermissionsSaved,
                        StatusCodes.Status200OK,
                        result,
                        reloadUrl);

                case RolePermissionSaveStatus.NoChanges:
                    return JsonPermissionSave(
                        true,
                        Constants.AgencyRoles.PermissionsUnchanged,
                        StatusCodes.Status200OK,
                        result,
                        reloadUrl);

                case RolePermissionSaveStatus.NotFound:
                case RolePermissionSaveStatus.InvalidRole:
                    return JsonPermissionSave(
                        false,
                        Constants.AgencyRoles.NotFound,
                        StatusCodes.Status404NotFound,
                        reloadUrl: reloadUrl);

                case RolePermissionSaveStatus.InvalidPermissionSelection:
                    return JsonPermissionSave(
                        false,
                        Constants.AgencyRoles.PermissionSaveInvalidSelection,
                        StatusCodes.Status400BadRequest,
                        reloadUrl: reloadUrl);

                case RolePermissionSaveStatus.DependencyViolation:
                    return JsonPermissionSave(
                        false,
                        string.IsNullOrWhiteSpace(result.Message)
                            ? Constants.AgencyRoles.PermissionSaveInvalidSelection
                            : result.Message,
                        StatusCodes.Status400BadRequest,
                        result,
                        reloadUrl);

                case RolePermissionSaveStatus.ConcurrencyConflict:
                    return JsonPermissionSave(
                        false,
                        Constants.AgencyRoles.PermissionConcurrencyConflict,
                        StatusCodes.Status409Conflict,
                        reloadUrl: reloadUrl);

                case RolePermissionSaveStatus.CatalogChanged:
                    return JsonPermissionSave(
                        false,
                        Constants.AgencyRoles.PermissionCatalogChanged,
                        StatusCodes.Status409Conflict,
                        reloadUrl: reloadUrl);

                case RolePermissionSaveStatus.InvalidRequest:
                    return JsonPermissionSave(
                        false,
                        Constants.AgencyRoles.PermissionSaveInvalidRequest,
                        StatusCodes.Status400BadRequest,
                        reloadUrl: reloadUrl);

                default:
                    return JsonPermissionSave(
                        false,
                        Constants.AgencyRoles.PermissionSaveFailure,
                        StatusCodes.Status500InternalServerError,
                        reloadUrl: reloadUrl);
            }
        }

        /// <summary>
        /// Maps a clone result onto the standardized AJAX payload.
        /// </summary>
        private IActionResult MapCloneRoleResult(CloneAgencyRoleResult result, int sourceRoleId)
        {
            var reloadUrl = Url.Action(nameof(CloneRole), new { id = sourceRoleId });
            var listingUrl = Url.Action(nameof(ListOfRoles));
            switch (result.Status)
            {
                case CloneAgencyRoleStatus.Success:
                    TempData["RowsAffected"] = 1;
                    TempData["Message"] = Constants.AgencyRoles.Cloned;
                    return JsonCloneRole(
                        true,
                        Constants.AgencyRoles.Cloned,
                        StatusCodes.Status200OK,
                        result,
                        listingUrl);

                case CloneAgencyRoleStatus.DuplicateName:
                    return JsonCloneRole(
                        false,
                        string.IsNullOrWhiteSpace(result.Message)
                            ? Constants.AgencyRoles.RoleNameDuplicate
                            : result.Message,
                        StatusCodes.Status400BadRequest,
                        redirectUrl: reloadUrl);

                case CloneAgencyRoleStatus.InvalidRoleName:
                    return JsonCloneRole(
                        false,
                        Constants.AgencyRoles.RoleNameRequired,
                        StatusCodes.Status400BadRequest,
                        redirectUrl: reloadUrl);

                case CloneAgencyRoleStatus.InvalidSourceRole:
                    return JsonCloneRole(
                        false,
                        Constants.AgencyRoles.NotFound,
                        StatusCodes.Status404NotFound,
                        redirectUrl: listingUrl);

                case CloneAgencyRoleStatus.InvalidPermissionSelection:
                    return JsonCloneRole(
                        false,
                        Constants.AgencyRoles.PermissionSaveInvalidSelection,
                        StatusCodes.Status400BadRequest,
                        redirectUrl: reloadUrl);

                case CloneAgencyRoleStatus.DependencyViolation:
                    return JsonCloneRole(
                        false,
                        string.IsNullOrWhiteSpace(result.Message)
                            ? Constants.AgencyRoles.PermissionSaveInvalidSelection
                            : result.Message,
                        StatusCodes.Status400BadRequest,
                        result,
                        reloadUrl);

                case CloneAgencyRoleStatus.ConcurrencyConflict:
                    return JsonCloneRole(
                        false,
                        Constants.AgencyRoles.CloneConcurrencyConflict,
                        StatusCodes.Status409Conflict,
                        redirectUrl: reloadUrl);

                case CloneAgencyRoleStatus.CatalogChanged:
                    return JsonCloneRole(
                        false,
                        Constants.AgencyRoles.PermissionCatalogChanged,
                        StatusCodes.Status409Conflict,
                        redirectUrl: reloadUrl);

                case CloneAgencyRoleStatus.InvalidRequest:
                    return JsonCloneRole(
                        false,
                        string.IsNullOrWhiteSpace(result.Message)
                            ? Constants.AgencyRoles.CloneInvalidRequest
                            : result.Message,
                        StatusCodes.Status400BadRequest,
                        redirectUrl: reloadUrl);

                default:
                    return JsonCloneRole(
                        false,
                        Constants.AgencyRoles.CloneFailure,
                        StatusCodes.Status500InternalServerError,
                        redirectUrl: reloadUrl);
            }
        }

        /// <summary>
        /// Returns the clone AJAX contract, including the new role id and listing redirect when creation succeeded.
        /// </summary>
        private JsonResult JsonCloneRole(
            bool success,
            string message,
            int statusCode,
            CloneAgencyRoleResult? result = null,
            string? redirectUrl = null)
        {
            return new JsonResult(new
            {
                success,
                message,
                roleId = result?.RoleId ?? 0,
                grantedPermissionCount = result?.GrantedPermissionCount ?? 0,
                redirectUrl
            })
            {
                StatusCode = statusCode
            };
        }

        /// <summary>
        /// Returns the permission-save AJAX contract, including the updated rowversion when the save completed.
        /// </summary>
        private JsonResult JsonPermissionSave(
            bool success,
            string message,
            int statusCode,
            RolePermissionSaveResult? result = null,
            string? reloadUrl = null)
        {
            return new JsonResult(new
            {
                success,
                message,
                grantedCount = result?.GrantedCount ?? 0,
                revokedCount = result?.RevokedCount ?? 0,
                selectedCount = result?.SelectedCount ?? 0,
                rowVersion = result is { RowVersion.Length: > 0 } ? Convert.ToBase64String(result.RowVersion) : null,
                noChanges = result?.Status == RolePermissionSaveStatus.NoChanges,
                reloadUrl
            })
            {
                StatusCode = statusCode
            };
        }
        #endregion
    }
}
