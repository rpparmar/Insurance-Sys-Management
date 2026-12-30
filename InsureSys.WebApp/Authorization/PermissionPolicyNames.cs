using InsuranceSys.Application.Constants;
using InsuranceSys.Domain.Permissions;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Builds authorization policy names from catalogue permission codes.
/// </summary>
public static class PermissionPolicyNames
{
    /// <summary>
    /// Returns the namespaced policy for a catalogue code, or the invalid policy when the code is not registered.
    /// </summary>
    public static string For(string? permissionCode)
    {
        if (string.IsNullOrWhiteSpace(permissionCode) || !PermissionCatalog.Exists(permissionCode))
            return PermissionAuthorizationConstants.InvalidPolicyName;

        return PermissionAuthorizationConstants.PolicyPrefix + permissionCode.Trim();
    }

    /// <summary>
    /// True when the policy name belongs to the permission authorization framework.
    /// </summary>
    public static bool IsPermissionPolicy(string? policyName) =>
        !string.IsNullOrWhiteSpace(policyName)
        && policyName.StartsWith(PermissionAuthorizationConstants.PolicyPrefix, StringComparison.Ordinal);
}
