using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PermissionCache;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Calculates employee permissions from Master identity, the current tenant role assignment, and employee overrides.
    /// Shared snapshots are reused only after an authoritative membership and version check.
    /// </summary>
    public sealed class EmployeePermissionResolver : IEmployeePermissionResolver
    {
        private readonly ISubUsersService _subUsersService;
        private readonly IAgencyUserRoleService _agencyUserRoleService;
        private readonly IAgencyRolePermissionService _agencyRolePermissionService;
        private readonly IEmployeePermissionOverrideStore _overrideStore;
        private readonly IPermissionCacheCoordinator _permissionCache;
        private readonly IPermissionCacheTenantBinding _tenantBinding;
        private readonly ITenantConnectionResolver _tenantConnectionResolver;
        private readonly Dictionary<(int AgencyId, int UserId), EmployeePermissionResolutionResult> _requestCache = [];

        /// <summary>
        /// Creates the resolver with Master employee lookup, tenant reads, and the permission cache boundary.
        /// </summary>
        public EmployeePermissionResolver(
            ISubUsersService subUsersService,
            IAgencyUserRoleService agencyUserRoleService,
            IAgencyRolePermissionService agencyRolePermissionService,
            IEmployeePermissionOverrideStore overrideStore,
            IPermissionCacheCoordinator permissionCache,
            IPermissionCacheTenantBinding tenantBinding,
            ITenantConnectionResolver tenantConnectionResolver)
        {
            _subUsersService = subUsersService;
            _agencyUserRoleService = agencyUserRoleService;
            _agencyRolePermissionService = agencyRolePermissionService;
            _overrideStore = overrideStore;
            _permissionCache = permissionCache;
            _tenantBinding = tenantBinding;
            _tenantConnectionResolver = tenantConnectionResolver;
        }

        #region Public Methods
        /// <inheritdoc />
        public async Task<EmployeePermissionResolutionResult> ResolveAsync(
            int agencyId,
            int employeeUserId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (agencyId <= 0 || employeeUserId <= 0)
                return EmployeePermissionResolutionResult.NotFound();

            var cacheKey = (agencyId, employeeUserId);
            if (_requestCache.TryGetValue(cacheKey, out var cached))
                return cached;

            var result = await ResolveCoreAsync(agencyId, employeeUserId, cancellationToken).ConfigureAwait(false);
            if (result.EmployeeFound)
                _requestCache[cacheKey] = result;

            return result;
        }

        /// <inheritdoc />
        public void Invalidate(int agencyId, int employeeUserId)
        {
            _requestCache.Remove((agencyId, employeeUserId));
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Verifies Master membership and tenant routing, then loads a consistent assignment snapshot and calculates permissions.
        /// </summary>
        private async Task<EmployeePermissionResolutionResult> ResolveCoreAsync(
            int agencyId,
            int employeeUserId,
            CancellationToken cancellationToken)
        {
            var employee = await _subUsersService
                .GetEmployeeMembershipAsync(employeeUserId, agencyId)
                .ConfigureAwait(false);

            if (employee == null
                || employee.IsDeleted
                || !employee.IsSubUser
                || employee.Role != (int)Roles.Agent)
            {
                return EmployeePermissionResolutionResult.NotFound();
            }

            cancellationToken.ThrowIfCancellationRequested();

            var routingIdentity = await _tenantConnectionResolver
                .GetVerifiedTenantRoutingIdentityAsync(agencyId)
                .ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(routingIdentity))
                throw new InvalidOperationException(PermissionCacheMessages.TenantBindingUnavailable);

            _tenantBinding.SetRoutingIdentity(routingIdentity);

            if (!_permissionCache.IsCrossRequestReuseEnabled)
            {
                var assignment = await _agencyUserRoleService
                    .GetAssignedRoleAsync(employeeUserId)
                    .ConfigureAwait(false);
                var loaded = await LoadGrantsAndOverridesAsync(
                    agencyId,
                    employeeUserId,
                    assignment,
                    cancellationToken).ConfigureAwait(false);
                return EmployeePermissionResolutionResult.Found(
                    EmployeePermissionCalculator.Calculate(employee, assignment, loaded.StoredGrants, loaded.StoredOverrides));
            }

            for (var attempt = 1; attempt <= PermissionCacheConstants.MaxHydrationAttempts; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var assignment = await _agencyUserRoleService
                    .GetAssignedRoleAsync(employeeUserId)
                    .ConfigureAwait(false);

                var loaded = await LoadGrantsAndOverridesAsync(
                    agencyId,
                    employeeUserId,
                    assignment,
                    cancellationToken).ConfigureAwait(false);

                var confirmed = await _agencyUserRoleService
                    .GetAssignedRoleAsync(employeeUserId)
                    .ConfigureAwait(false);

                if (!SameProjection(assignment, confirmed))
                    continue;

                if (loaded.PublishRoleGrants != null)
                    await PublishSafelyAsync(() => _permissionCache.PublishRoleGrantsAsync(loaded.PublishRoleGrants, cancellationToken))
                        .ConfigureAwait(false);
                if (loaded.PublishOverrides != null)
                    await PublishSafelyAsync(() => _permissionCache.PublishOverridesAsync(loaded.PublishOverrides, cancellationToken))
                        .ConfigureAwait(false);

                return EmployeePermissionResolutionResult.Found(
                    EmployeePermissionCalculator.Calculate(employee, confirmed, loaded.StoredGrants, loaded.StoredOverrides));
            }

            throw new InvalidOperationException(PermissionCacheMessages.InconsistentSnapshot);
        }

        private async Task<HydratedPermissionData> LoadGrantsAndOverridesAsync(
            int agencyId,
            int employeeUserId,
            AgencyUserRoleDto? assignment,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<string> storedGrants = [];
            IReadOnlyList<EmployeePermissionOverrideDto> storedOverrides = [];
            RoleGrantSnapshot? publishRoleGrants = null;
            EmployeeOverrideSnapshot? publishOverrides = null;

            if (assignment != null && !assignment.RoleIsMissing && !assignment.RoleIsDeleted)
            {
                var grantLoad = await LoadRoleGrantsAsync(agencyId, assignment, cancellationToken).ConfigureAwait(false);
                storedGrants = grantLoad.Codes;
                publishRoleGrants = grantLoad.SnapshotToPublish;

                var overrideLoad = await LoadOverridesAsync(agencyId, employeeUserId, assignment, cancellationToken)
                    .ConfigureAwait(false);
                storedOverrides = overrideLoad.Overrides;
                publishOverrides = overrideLoad.SnapshotToPublish;
            }
            else if (assignment != null)
            {
                var overrideLoad = await LoadOverridesAsync(agencyId, employeeUserId, assignment, cancellationToken)
                    .ConfigureAwait(false);
                storedOverrides = overrideLoad.Overrides;
                publishOverrides = overrideLoad.SnapshotToPublish;
            }

            return new HydratedPermissionData(storedGrants, storedOverrides, publishRoleGrants, publishOverrides);
        }

        private async Task<(IReadOnlyList<string> Codes, RoleGrantSnapshot? SnapshotToPublish)> LoadRoleGrantsAsync(
            int agencyId,
            AgencyUserRoleDto assignment,
            CancellationToken cancellationToken)
        {
            if (_permissionCache.IsCrossRequestReuseEnabled
                && assignment.RoleRowVersion is { Length: > 0 })
            {
                var lookup = await _permissionCache
                    .GetRoleGrantsAsync(agencyId, assignment.RoleId, assignment.RoleRowVersion, cancellationToken)
                    .ConfigureAwait(false);
                if (lookup.Status == PermissionCacheLookupStatus.Hit && lookup.Snapshot != null)
                    return (lookup.Snapshot.StoredGrantCodes, null);
            }

            var rolePermissions = await _agencyRolePermissionService
                .GetRolePermissionsAsync(assignment.RoleId)
                .ConfigureAwait(false);
            var codes = rolePermissions?.GrantedPermissionCodes ?? [];

            if (!_permissionCache.IsCrossRequestReuseEnabled
                || rolePermissions == null
                || !HasMatchingRoleVersion(assignment.RoleRowVersion, rolePermissions.RowVersion))
            {
                return (codes, null);
            }

            var snapshot = new RoleGrantSnapshot
            {
                Metadata = _permissionCache.CreateMetadata(agencyId, PermissionCacheSnapshotKind.RoleGrants),
                RoleId = assignment.RoleId,
                RoleRowVersionHex = Convert.ToHexString(rolePermissions.RowVersion),
                IsActive = rolePermissions.IsActive,
                StoredGrantCodes = codes
            };
            return (codes, snapshot);
        }

        private async Task<(IReadOnlyList<EmployeePermissionOverrideDto> Overrides, EmployeeOverrideSnapshot? SnapshotToPublish)> LoadOverridesAsync(
            int agencyId,
            int employeeUserId,
            AgencyUserRoleDto assignment,
            CancellationToken cancellationToken)
        {
            if (_permissionCache.IsCrossRequestReuseEnabled
                && assignment.RowVersion is { Length: > 0 })
            {
                var lookup = await _permissionCache
                    .GetOverridesAsync(
                        agencyId,
                        employeeUserId,
                        assignment.RowVersion,
                        assignment.OverrideRevision,
                        cancellationToken)
                    .ConfigureAwait(false);
                if (lookup.Status == PermissionCacheLookupStatus.Hit && lookup.Snapshot != null)
                    return (ToOverrideDtos(lookup.Snapshot), null);
            }

            var storedOverrides = await _overrideStore.GetOverridesAsync(employeeUserId).ConfigureAwait(false);
            if (!_permissionCache.IsCrossRequestReuseEnabled || assignment.RowVersion is not { Length: > 0 })
                return (storedOverrides, null);

            var allows = storedOverrides
                .Where(item => item.State == EmployeePermissionOverrideState.Allow)
                .Select(item => item.PermissionCode)
                .ToArray();
            var denies = storedOverrides
                .Where(item => item.State == EmployeePermissionOverrideState.Deny)
                .Select(item => item.PermissionCode)
                .ToArray();

            var snapshot = new EmployeeOverrideSnapshot
            {
                Metadata = _permissionCache.CreateMetadata(agencyId, PermissionCacheSnapshotKind.EmployeeOverrides),
                EmployeeUserId = employeeUserId,
                RoleId = assignment.RoleId,
                AssignmentRowVersionHex = Convert.ToHexString(assignment.RowVersion),
                OverrideRevision = assignment.OverrideRevision,
                HasVerifiedAssignment = true,
                AllowCodes = allows,
                DenyCodes = denies
            };
            return (storedOverrides, snapshot);
        }

        private static IReadOnlyList<EmployeePermissionOverrideDto> ToOverrideDtos(EmployeeOverrideSnapshot snapshot)
        {
            var items = new List<EmployeePermissionOverrideDto>(snapshot.AllowCodes.Count + snapshot.DenyCodes.Count);
            foreach (var code in snapshot.AllowCodes)
            {
                items.Add(new EmployeePermissionOverrideDto
                {
                    PermissionCode = code,
                    State = EmployeePermissionOverrideState.Allow
                });
            }

            foreach (var code in snapshot.DenyCodes)
            {
                items.Add(new EmployeePermissionOverrideDto
                {
                    PermissionCode = code,
                    State = EmployeePermissionOverrideState.Deny
                });
            }

            return items;
        }

        private static bool SameProjection(AgencyUserRoleDto? left, AgencyUserRoleDto? right)
        {
            if (left == null || right == null)
                return left == null && right == null;

            return left.UserId == right.UserId
                && left.RoleId == right.RoleId
                && left.OverrideRevision == right.OverrideRevision
                && left.RoleIsActive == right.RoleIsActive
                && left.RoleIsDeleted == right.RoleIsDeleted
                && left.RoleIsMissing == right.RoleIsMissing
                && left.RowVersion.AsSpan().SequenceEqual(right.RowVersion)
                && left.RoleRowVersion.AsSpan().SequenceEqual(right.RoleRowVersion);
        }

        private static bool HasMatchingRoleVersion(byte[] assignmentRoleVersion, byte[] loadedRoleVersion) =>
            assignmentRoleVersion.Length > 0
            && loadedRoleVersion.Length > 0
            && assignmentRoleVersion.AsSpan().SequenceEqual(loadedRoleVersion);

        private static async Task PublishSafelyAsync(Func<Task> publish)
        {
            try
            {
                await publish().ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                // A cache publish failure must not change the calculated result.
            }
        }

        private sealed record HydratedPermissionData(
            IReadOnlyList<string> StoredGrants,
            IReadOnlyList<EmployeePermissionOverrideDto> StoredOverrides,
            RoleGrantSnapshot? PublishRoleGrants,
            EmployeeOverrideSnapshot? PublishOverrides);
        #endregion
    }
}
