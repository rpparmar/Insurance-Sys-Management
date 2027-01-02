using System.Globalization;
using InsuranceSys.Application.Interface;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Helper;

/// <summary>
/// Permission-scoped assignee lookup for Customer Management.
/// Leaves the legacy MappedAgencyUser helper unchanged for other callers.
/// </summary>
internal static class CustomerAssignmentHelper
{
    /// <summary>
    /// Builds the Assigned To select list for an authorized Customer Assign caller.
    /// Returns null when the caller cannot assign.
    /// </summary>
    public static async Task<List<SelectListItem>?> BuildSelectListAsync(
        bool canAssign,
        int agencyId,
        ISubUsersService subUsers,
        int? selectedUserId,
        int? storedUserId,
        bool isEdit)
    {
        if (!canAssign || agencyId <= 0)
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
}
