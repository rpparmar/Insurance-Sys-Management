using InsuranceSys.Domain.Permissions;

namespace Insurancesys.web.Models;

/// <summary>
/// Manage Permissions preview page for one agency role.
/// Checkbox selections are not stored on this model.
/// </summary>
public sealed class RolePermissionViewModel
{
    /// <summary>Selected agency role id.</summary>
    public int RoleId { get; init; }

    /// <summary>Selected role name.</summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>Optional role description.</summary>
    public string? Description { get; init; }

    /// <summary>True when the role is active.</summary>
    public bool IsActive { get; init; }

    /// <summary>Number of catalogue modules.</summary>
    public int TotalModules { get; init; }

    /// <summary>Number of catalogue permissions.</summary>
    public int TotalPermissions { get; init; }

    /// <summary>Standard matrix columns that at least one permission uses.</summary>
    public IReadOnlyList<PermissionAction> StandardActions { get; init; } = [];

    /// <summary>Catalogue modules in display order.</summary>
    public IReadOnlyList<PermissionModuleViewModel> Modules { get; init; } = [];
}
