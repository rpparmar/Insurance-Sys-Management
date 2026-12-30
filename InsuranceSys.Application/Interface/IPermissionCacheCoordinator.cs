using InsuranceSys.Application.PermissionCache;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Scoped coordinator for permission snapshot retrieval, publication, and removal.
/// The live resolver does not serve shared snapshots through this contract in the current phase.
/// </summary>
public interface IPermissionCacheCoordinator
{
    #region Contract
    /// <summary>
    /// True only when configuration and the current phase both allow cross-request reuse.
    /// </summary>
    bool IsCrossRequestReuseEnabled { get; }

    /// <summary>Reads an assignment hint. The snapshot cannot prove current membership.</summary>
    Task<PermissionCacheLookupResult<EmployeeAssignmentSnapshot>> GetAssignmentAsync(
        int agencyId,
        int employeeUserId,
        byte[] assignmentRowVersion,
        long overrideRevision,
        CancellationToken cancellationToken = default);

    /// <summary>Reads shared recognized grants for one agency role version.</summary>
    Task<PermissionCacheLookupResult<RoleGrantSnapshot>> GetRoleGrantsAsync(
        int agencyId,
        int roleId,
        byte[] roleRowVersion,
        CancellationToken cancellationToken = default);

    /// <summary>Reads explicit Allows and Denies for one assignment generation.</summary>
    Task<PermissionCacheLookupResult<EmployeeOverrideSnapshot>> GetOverridesAsync(
        int agencyId,
        int employeeUserId,
        byte[] assignmentRowVersion,
        long overrideRevision,
        CancellationToken cancellationToken = default);

    /// <summary>Publishes an assignment hint after a successful authorized read.</summary>
    Task PublishAssignmentAsync(
        EmployeeAssignmentSnapshot snapshot,
        CancellationToken cancellationToken = default);

    /// <summary>Publishes shared role grants after a successful authorized read.</summary>
    Task PublishRoleGrantsAsync(
        RoleGrantSnapshot snapshot,
        CancellationToken cancellationToken = default);

    /// <summary>Publishes employee overrides after a verified assignment read.</summary>
    Task PublishOverridesAsync(
        EmployeeOverrideSnapshot snapshot,
        CancellationToken cancellationToken = default);

    /// <summary>Removes one assignment hint.</summary>
    Task RemoveAssignmentAsync(
        int agencyId,
        int employeeUserId,
        byte[] assignmentRowVersion,
        long overrideRevision,
        CancellationToken cancellationToken = default);

    /// <summary>Removes shared role grants for one role version.</summary>
    Task RemoveRoleGrantsAsync(
        int agencyId,
        int roleId,
        byte[] roleRowVersion,
        CancellationToken cancellationToken = default);

    /// <summary>Removes employee overrides for one assignment generation.</summary>
    Task RemoveOverridesAsync(
        int agencyId,
        int employeeUserId,
        byte[] assignmentRowVersion,
        long overrideRevision,
        CancellationToken cancellationToken = default);
    #endregion
}
