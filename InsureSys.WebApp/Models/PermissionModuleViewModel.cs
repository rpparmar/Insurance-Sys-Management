namespace Insurancesys.web.Models;

/// <summary>
/// One module row on the Manage Permissions preview page.
/// </summary>
public sealed class PermissionModuleViewModel
{
    /// <summary>Stable module key.</summary>
    public required string ModuleKey { get; init; }

    /// <summary>Label shown on the matrix.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Short explanation of the module.</summary>
    public required string Description { get; init; }

    /// <summary>Metronic-compatible icon class.</summary>
    public required string IconClass { get; init; }

    /// <summary>Logical group key.</summary>
    public required string GroupKey { get; init; }

    /// <summary>Logical group label.</summary>
    public required string GroupDisplayName { get; init; }

    /// <summary>Standard permissions for this module.</summary>
    public required IReadOnlyList<PermissionItemViewModel> StandardPermissions { get; init; }

    /// <summary>Advanced permissions for this module.</summary>
    public required IReadOnlyList<PermissionItemViewModel> AdvancedPermissions { get; init; }

    /// <summary>Finds the standard permission for a matrix action, if the module supports it.</summary>
    public PermissionItemViewModel? FindStandard(InsuranceSys.Domain.Permissions.PermissionAction action) =>
        StandardPermissions.FirstOrDefault(permission => permission.Action == action);
}
