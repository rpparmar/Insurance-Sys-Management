namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Explicit employee Allows and Denies bound to one assignment generation and override revision.
/// An empty collection is valid only when <see cref="HasVerifiedAssignment"/> is true.
/// </summary>
public sealed class EmployeeOverrideSnapshot
{
    /// <summary>Bound cache metadata.</summary>
    public required PermissionCacheEntryMetadata Metadata { get; init; }

    /// <summary>Master employee UserId.</summary>
    public int EmployeeUserId { get; init; }

    /// <summary>Assigned agency role id at the time of the snapshot.</summary>
    public int RoleId { get; init; }

    /// <summary>Hex-encoded assignment RowVersion.</summary>
    public required string AssignmentRowVersionHex { get; init; }

    /// <summary>Override collection revision.</summary>
    public long OverrideRevision { get; init; }

    /// <summary>True when a current assignment was verified before the snapshot was published.</summary>
    public bool HasVerifiedAssignment { get; init; }

    /// <summary>Recognized explicit Allow codes.</summary>
    public required IReadOnlyList<string> AllowCodes { get; init; }

    /// <summary>Recognized explicit Deny codes.</summary>
    public required IReadOnlyList<string> DenyCodes { get; init; }
}
