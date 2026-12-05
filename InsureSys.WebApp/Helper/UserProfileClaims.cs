using System;
using System.Linq;
using System.Security.Claims;
using InsuranceSys.Domain.Enums;

namespace Insurancesys.web.Helper
{
    public static class UserProfileClaims
    {
        public static string GetEmail(this ClaimsPrincipal? user)
        {
            return user?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        }

        public static string GetFirstName(this ClaimsPrincipal? user)
        {
            return user?.FindFirstValue("FirstName") ?? string.Empty;
        }

        public static string GetLastName(this ClaimsPrincipal? user)
        {
            return user?.FindFirstValue("LastName") ?? string.Empty;
        }

        public static string GetDisplayName(this ClaimsPrincipal? user)
        {
            var displayName = user?.FindFirstValue("DisplayName");
            if (!string.IsNullOrWhiteSpace(displayName))
                return displayName.Trim();

            var first = (user?.GetFirstName() ?? string.Empty).Trim();
            var last = (user?.GetLastName() ?? string.Empty).Trim();
            var combined = string.Join(" ", new[] { first, last }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (!string.IsNullOrWhiteSpace(combined))
                return combined;

            return user?.Identity?.Name ?? string.Empty;
        }

        public static string GetRoleName(this ClaimsPrincipal? user)
        {
            return user?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        }

        /// <summary>
        /// The creator's AgencyUsers.UserId from ClaimTypes.NameIdentifier.
        /// SuperAdmin has no tenant user, so the value is null. A missing or non-positive claim is also null.
        /// </summary>
        public static int? GetCreatorAgencyUserId(this ClaimsPrincipal? user)
        {
            if (string.Equals(user?.FindFirstValue(ClaimTypes.Role), nameof(Roles.SuperAdmin), StringComparison.Ordinal))
                return null;

            var claim = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(claim, out var userId) && userId > 0)
                return userId;

            return null;
        }

        /// <summary>
        /// The signed-in master AgencyDetails.AgencyId.
        /// A missing claim, a non-positive value, and SuperAdmin all return null.
        /// </summary>
        public static int? GetAgencyId(this ClaimsPrincipal? user)
        {
            var claim = user?.FindFirstValue("AgencyId");
            if (int.TryParse(claim, out var agencyId) && agencyId > 0)
                return agencyId;

            return null;
        }

        public static string GetAvatarLetter(this ClaimsPrincipal? user, string fallback = "?")
        {
            var name = GetDisplayName(user);
            if (string.IsNullOrWhiteSpace(name))
                return fallback;

            return name.Trim().Substring(0, 1).ToUpperInvariant();
        }
    }
}

