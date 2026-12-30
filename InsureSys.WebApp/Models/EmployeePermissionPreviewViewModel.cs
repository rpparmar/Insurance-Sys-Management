using InsuranceSys.Application.DTO;

namespace Insurancesys.web.Models;

/// <summary>
/// Read-only employee permission preview. Counts are calculated for the request and are not stored.
/// </summary>
public sealed class EmployeePermissionPreviewViewModel
{
    /// <summary>Master AgencyUsers.UserId.</summary>
    public int EmployeeUserId { get; init; }

    /// <summary>Employee display name.</summary>
    public string EmployeeDisplayName { get; init; } = string.Empty;

    /// <summary>Login username.</summary>
    public string Username { get; init; } = string.Empty;

    /// <summary>True when the employee account is active.</summary>
    public bool EmployeeIsActive { get; init; }

    /// <summary>Assigned role id, or null when unassigned.</summary>
    public int? AssignedRoleId { get; init; }

    /// <summary>Assigned role name, Unassigned, or Unavailable.</summary>
    public string AssignedRoleName { get; init; } = string.Empty;

    /// <summary>True when the assigned role exists and is active.</summary>
    public bool AssignedRoleIsActive { get; init; }

    /// <summary>True when Manage Role Permissions can open a non-deleted assigned role.</summary>
    public bool HasManageableRole { get; init; }

    /// <summary>Primary resolution status.</summary>
    public EmployeePermissionResolutionStatus ResolutionStatus { get; init; }

    /// <summary>Permission source shown on the employee card.</summary>
    public string PermissionSource { get; init; } = string.Empty;

    /// <summary>Number of registered employee-delegable permissions.</summary>
    public int TotalPermissions { get; init; }

    /// <summary>Recognized stored role grants before eligibility and prerequisite evaluation.</summary>
    public int ConfiguredPermissionCount { get; init; }

    /// <summary>Number of recognized explicit Allow overrides.</summary>
    public int ExplicitAllowCount { get; init; }

    /// <summary>Number of recognized explicit Deny overrides.</summary>
    public int ExplicitDenyCount { get; init; }

    /// <summary>Number of permissions that currently inherit the role.</summary>
    public int InheritedCount { get; init; }

    /// <summary>True when Customize Permissions can open for this employee.</summary>
    public bool CanCustomize { get; init; }

    /// <summary>Number of calculated effective permissions.</summary>
    public int EffectivePermissionCount { get; init; }

    /// <summary>Total available permissions minus effective permissions.</summary>
    public int UnavailablePermissionCount { get; init; }

    /// <summary>Modules that contain at least one effective permission.</summary>
    public int AccessibleModuleCount { get; init; }

    /// <summary>Number of catalogue modules.</summary>
    public int TotalModuleCount { get; init; }

    /// <summary>Administrative warnings for this preview.</summary>
    public IReadOnlyList<string> ConfigurationWarnings { get; init; } = [];

    /// <summary>Read-only permission matrix built from the catalogue.</summary>
    public RolePermissionViewModel PermissionMatrix { get; init; } = new();

    /// <summary>True when authoritative permission information could not be retrieved.</summary>
    public bool RetrievalFailed { get; init; }

    /// <summary>Safe error text shown when retrieval fails.</summary>
    public string? RetrievalFailureMessage { get; init; }
}
