using Insurancesys.web.Helper;
using Insurancesys.web.Models;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers
{
    /// <summary>
    /// AgencyAdmin listing, create, and edit of agency-defined roles. Status changes and permissions are not part of this phase.
    /// </summary>
    [Authorize(Roles = "AgencyAdmin", AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public class AgencyRoleController : Controller
    {
        private readonly IAgencyRoleService _agencyRoleService;

        /// <summary>
        /// Creates the controller with the tenant role service.
        /// </summary>
        public AgencyRoleController(IAgencyRoleService agencyRoleService)
        {
            _agencyRoleService = agencyRoleService;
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
        #endregion
    }
}
