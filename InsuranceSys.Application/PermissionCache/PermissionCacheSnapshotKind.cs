namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Logical permission cache data sets. Effective per-user results are never stored.
/// </summary>
public enum PermissionCacheSnapshotKind
{
    /// <summary>Employee assignment hint keyed by agency and employee.</summary>
    Assignment = 1,

    /// <summary>Shared recognized role grants keyed by agency and role.</summary>
    RoleGrants = 2,

    /// <summary>Explicit employee Allows and Denies keyed by agency and employee.</summary>
    EmployeeOverrides = 3
}
