using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Evicts permission snapshots after a committed write. Versioned keys remain the freshness safeguard when eviction fails.
/// </summary>
public interface IPermissionCacheInvalidator
{
    #region Contract
    /// <summary>
    /// Evicts shared role-grant state for one role after a committed grant, metadata, activation, or deletion write.
    /// </summary>
    Task AfterRoleCommittedAsync(
        int roleId,
        byte[]? previousRoleRowVersion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Evicts one employee's assignment, overrides, and request memo after a committed assignment or eligibility change.
    /// </summary>
    Task AfterEmployeeCommittedAsync(
        int agencyId,
        int employeeUserId,
        AgencyUserRoleDto? previousAssignment,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Evicts one employee's override snapshots after a committed override save or reset.
    /// Shared role grants stay valid.
    /// </summary>
    Task AfterEmployeeOverridesCommittedAsync(
        int agencyId,
        int employeeUserId,
        AgencyUserRoleDto? previousAssignment,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Requires the next permission resolve to revalidate tenant routing after agency deactivation or remapping.
    /// </summary>
    Task AfterAgencyRoutingCommittedAsync(
        int agencyId,
        CancellationToken cancellationToken = default);
    #endregion
}
