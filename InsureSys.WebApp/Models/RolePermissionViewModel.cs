using InsuranceSys.Domain.Permissions;

namespace Insurancesys.web.Models;

/// <summary>
/// Manage Permissions page for one agency role.
/// Checkbox selections belong to this request only.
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

    /// <summary>Current role rowversion as Base64.</summary>
    public string RowVersion { get; init; } = string.Empty;

    /// <summary>Catalogue fingerprint used to reject a stale permission page.</summary>
    public string CatalogVersion { get; init; } = string.Empty;

    /// <summary>Number of catalogue modules.</summary>
    public int TotalModules { get; init; }

    /// <summary>Number of catalogue permissions.</summary>
    public int TotalPermissions { get; init; }

    /// <summary>Number of catalogue permissions currently granted to the role.</summary>
    public int SelectedCount { get; init; }

    /// <summary>Standard matrix columns that at least one permission uses.</summary>
    public IReadOnlyList<PermissionAction> StandardActions { get; init; } = [];

    /// <summary>Catalogue modules in display order.</summary>
    public IReadOnlyList<PermissionModuleViewModel> Modules { get; init; } = [];

    /// <summary>True when stored grants are missing one or more current prerequisites.</summary>
    public bool HasDependencyInconsistencies { get; init; }

    /// <summary>Server-generated dependency metadata consumed by the permission matrix script.</summary>
    public string DependencyMetadataJson { get; init; } = "{}";

    /// <summary>True when the matrix is rendered as a read-only employee preview.</summary>
    public bool IsReadOnly { get; init; }
}
