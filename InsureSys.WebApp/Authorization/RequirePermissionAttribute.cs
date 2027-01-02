using Microsoft.AspNetCore.Authorization;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Declares that an endpoint requires one catalogue permission.
/// Multiple attributes mean every listed permission must hold.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    /// <summary>
    /// Requires the supplied catalogue permission. Unknown or empty codes map to a deny policy.
    /// </summary>
    public RequirePermissionAttribute(string permissionCode)
    {
        PermissionCode = permissionCode ?? string.Empty;
        Policy = PermissionPolicyNames.For(PermissionCode);
    }

    /// <summary>Permission code supplied to the attribute.</summary>
    public string PermissionCode { get; }
}
