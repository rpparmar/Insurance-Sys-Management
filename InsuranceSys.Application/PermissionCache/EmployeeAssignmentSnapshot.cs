namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Compact assignment hint. This snapshot can never independently prove membership or the current assignment.
/// </summary>
public sealed class EmployeeAssignmentSnapshot
{
    /// <summary>Bound cache metadata.</summary>
    public required PermissionCacheEntryMetadata Metadata { get; init; }

    /// <summary>Master employee UserId.</summary>
    public int EmployeeUserId { get; init; }

    /// <summary>Assigned agency role id.</summary>
    public int RoleId { get; init; }

    /// <summary>Hex-encoded assignment RowVersion.</summary>
    public required string AssignmentRowVersionHex { get; init; }

    /// <summary>Override collection revision.</summary>
    public long OverrideRevision { get; init; }

    /// <summary>Hex-encoded role RowVersion when the role row exists.</summary>
    public string RoleRowVersionHex { get; init; } = string.Empty;

    /// <summary>Whether the assigned role is active.</summary>
    public bool RoleIsActive { get; init; }

    /// <summary>Whether the assigned role is soft-deleted.</summary>
    public bool RoleIsDeleted { get; init; }

    /// <summary>True when the mapping exists but the role row is missing.</summary>
    public bool RoleIsMissing { get; init; }
}
