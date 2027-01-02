using Microsoft.AspNetCore.Authorization;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Requires one registered catalogue permission for the current authenticated caller.
/// </summary>
public sealed class PermissionRequirement : IAuthorizationRequirement
{
    /// <summary>
    /// Creates a requirement for one catalogue permission code.
    /// </summary>
    public PermissionRequirement(string permissionCode)
    {
        PermissionCode = permissionCode;
    }

    /// <summary>Catalogue permission code that must be held.</summary>
    public string PermissionCode { get; }
}
