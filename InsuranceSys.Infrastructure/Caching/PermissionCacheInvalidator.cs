using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>
/// Best-effort permission cache eviction after committed writes. Failures never reverse the write.
/// </summary>
public sealed class PermissionCacheInvalidator : IPermissionCacheInvalidator
{
    private readonly IPermissionCacheCoordinator _coordinator;
    private readonly ISignedInAgencyAccessor _agencyAccessor;
    private readonly IPermissionCacheStore _store;
    private readonly IPermissionCacheTenantBinding _tenantBinding;
    private readonly ITenantConnectionResolver _tenantConnectionResolver;
    private readonly ILogger<PermissionCacheInvalidator> _logger;

    /// <summary>
    /// Creates the invalidator with the cache coordinator, signed-in agency accessor, and tenant routing verifier.
    /// </summary>
    public PermissionCacheInvalidator(
        IPermissionCacheCoordinator coordinator,
        ISignedInAgencyAccessor agencyAccessor,
        IPermissionCacheStore store,
        IPermissionCacheTenantBinding tenantBinding,
        ITenantConnectionResolver tenantConnectionResolver,
        ILogger<PermissionCacheInvalidator> logger)
    {
        _coordinator = coordinator;
        _agencyAccessor = agencyAccessor;
        _store = store;
        _tenantBinding = tenantBinding;
        _tenantConnectionResolver = tenantConnectionResolver;
        _logger = logger;
    }

    #region Public Methods
    /// <inheritdoc />
    public async Task AfterRoleCommittedAsync(
        int roleId,
        byte[]? previousRoleRowVersion,
        CancellationToken cancellationToken = default)
    {
        var agencyId = _agencyAccessor.GetAgencyId();
        if (agencyId is not > 0 || roleId <= 0)
            return;

        if (!await TryBindTenantAsync(agencyId.Value, cancellationToken).ConfigureAwait(false))
            return;

        await EvictSafelyAsync(
            () => previousRoleRowVersion is { Length: > 0 }
                ? _coordinator.RemoveRoleGrantsAsync(agencyId.Value, roleId, previousRoleRowVersion, cancellationToken)
                : Task.CompletedTask,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AfterEmployeeCommittedAsync(
        int agencyId,
        int employeeUserId,
        AgencyUserRoleDto? previousAssignment,
        CancellationToken cancellationToken = default)
    {
        if (agencyId <= 0 || employeeUserId <= 0)
            return;

        if (!await TryBindTenantAsync(agencyId, cancellationToken).ConfigureAwait(false))
            return;

        await EvictEmployeeAsync(agencyId, employeeUserId, previousAssignment, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AfterEmployeeOverridesCommittedAsync(
        int agencyId,
        int employeeUserId,
        AgencyUserRoleDto? previousAssignment,
        CancellationToken cancellationToken = default)
    {
        if (agencyId <= 0 || employeeUserId <= 0)
            return;

        if (!await TryBindTenantAsync(agencyId, cancellationToken).ConfigureAwait(false))
            return;

        await EvictEmployeeAsync(agencyId, employeeUserId, previousAssignment, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task AfterAgencyRoutingCommittedAsync(
        int agencyId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
    #endregion

    #region Private Helpers
    private async Task<bool> TryBindTenantAsync(int agencyId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.IsNullOrWhiteSpace(_tenantBinding.RoutingIdentity))
            return true;

        var routingIdentity = await _tenantConnectionResolver
            .GetVerifiedTenantRoutingIdentityAsync(agencyId)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(routingIdentity))
            return false;

        _tenantBinding.SetRoutingIdentity(routingIdentity);
        return true;
    }

    private async Task EvictEmployeeAsync(
        int agencyId,
        int employeeUserId,
        AgencyUserRoleDto? previousAssignment,
        CancellationToken cancellationToken)
    {
        if (previousAssignment == null)
            return;

        await EvictSafelyAsync(
            async () =>
            {
                await _coordinator.RemoveAssignmentAsync(
                    agencyId,
                    employeeUserId,
                    previousAssignment.RowVersion,
                    previousAssignment.OverrideRevision,
                    cancellationToken).ConfigureAwait(false);
                await _coordinator.RemoveOverridesAsync(
                    agencyId,
                    employeeUserId,
                    previousAssignment.RowVersion,
                    previousAssignment.OverrideRevision,
                    cancellationToken).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
    }

    private async Task EvictSafelyAsync(Func<Task> evict, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await evict().ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var hits = _store is MemoryPermissionCacheStore memoryStore ? memoryStore.HitCount : 0;
            var misses = _store is MemoryPermissionCacheStore memoryMissStore ? memoryMissStore.MissCount : 0;
            _logger.LogWarning(ex, PermissionCacheMessages.EvictionFailed, hits, misses);
        }
    }
    #endregion
}
