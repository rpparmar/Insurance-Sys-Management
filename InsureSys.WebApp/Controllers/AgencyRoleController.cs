using Insurancesys.web.Helper;
using InsuranceSys.Application;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers
{
    /// <summary>
    /// AgencyAdmin listing of agency-defined roles. Create, edit, and permission actions are not part of this phase.
    /// </summary>
    [Authorize(Roles = "AgencyAdmin", AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public class AgencyRoleController : Controller
    {
        private readonly IAgencyRoleService _agencyRoleService;

        /// <summary>
        /// Creates the controller with the tenant role listing service.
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
        #endregion
    }
}
