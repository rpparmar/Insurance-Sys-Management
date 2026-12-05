using System.Globalization;
using System.Security.Claims;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Helper
{
    /// <summary>
    /// Resolves the AgencyUsers.UserId stored in AssignedTo on a customer or a lead.
    /// A posted id is accepted only from an Agency Admin, and only when it is a sub user of their agency.
    /// </summary>
    public static class MappedAgencyUser
    {
        #region Public Methods

        /// <summary>
        /// True when the signed-in role is Agency Admin and the AgencyId claim is a positive int.
        /// </summary>
        public static bool CanChooseSubUser(ClaimsPrincipal? user, out int agencyId)
        {
            agencyId = 0;
            if (!string.Equals(user?.GetRoleName(), nameof(Roles.AgencyAdmin), StringComparison.Ordinal))
                return false;

            var claim = user?.FindFirstValue("AgencyId");
            return int.TryParse(claim, out agencyId) && agencyId > 0;
        }

        /// <summary>
        /// Resolves the mapped AgencyUsers.UserId.
        /// A blank choice keeps the creator on insert and the stored value on update.
        /// An Agent or SuperAdmin posted id is ignored.
        /// </summary>
        public static async Task<(bool IsValid, int? UserId)> ResolveAsync(
            ClaimsPrincipal? user,
            ISubUsersService subUsers,
            int? postedUserId,
            bool isEdit,
            int? storedUserId)
        {
            var posted = postedUserId is > 0 ? postedUserId : null;
            if (CanChooseSubUser(user, out var agencyId) && posted is int selectedId)
            {
                var allowed = await subUsers.GetActiveSubUsersAsync(agencyId, isEdit ? storedUserId : null);
                if (allowed.Any(option => option.UserId == selectedId))
                    return (true, selectedId);

                return (false, null);
            }

            if (!isEdit)
                return (true, user.GetCreatorAgencyUserId());

            return (true, storedUserId);
        }

        /// <summary>
        /// Builds the Assigned To dropdown. Returns null when the signed-in user must not see it.
        /// </summary>
        public static async Task<List<SelectListItem>?> BuildSelectListAsync(
            ClaimsPrincipal? user,
            ISubUsersService subUsers,
            int? selectedUserId,
            int? storedUserId,
            bool isEdit)
        {
            if (!CanChooseSubUser(user, out var agencyId))
                return null;

            var options = await subUsers.GetActiveSubUsersAsync(agencyId, isEdit ? storedUserId : null);
            var selected = selectedUserId?.ToString(CultureInfo.InvariantCulture);
            return options.Select(option => new SelectListItem
            {
                Value = option.UserId.ToString(CultureInfo.InvariantCulture),
                Text = option.DisplayName,
                Selected = selected != null && option.UserId.ToString(CultureInfo.InvariantCulture) == selected
            }).ToList();
        }

        #endregion
    }
}
