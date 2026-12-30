using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Calculates employee permissions from Master identity, the current tenant role assignment, and employee overrides.
    /// Calculated results are not persisted. Cross-request permission snapshots are not served in this phase.
    /// </summary>
    public sealed class EmployeePermissionResolver : IEmployeePermissionResolver
    {
        private readonly ISubUsersService _subUsersService;
        private readonly IAgencyUserRoleService _agencyUserRoleService;
        private readonly IAgencyRolePermissionService _agencyRolePermissionService;
        private readonly IEmployeePermissionOverrideStore _overrideStore;
        private readonly Dictionary<(int AgencyId, int UserId), EmployeePermissionResolutionResult> _requestCache = [];
        private readonly Dictionary<(int AgencyId, int UserId), Task<EmployeePermissionResolutionResult>> _inflight = [];
        private readonly object _sync = new();

        /// <summary>
        /// Creates the resolver with Master employee lookup, tenant assignment reads, role grant reads, and override reads.
        /// </summary>
        public EmployeePermissionResolver(
            ISubUsersService subUsersService,
            IAgencyUserRoleService agencyUserRoleService,
            IAgencyRolePermissionService agencyRolePermissionService,
            IEmployeePermissionOverrideStore overrideStore)
        {
            _subUsersService = subUsersService;
            _agencyUserRoleService = agencyUserRoleService;
            _agencyRolePermissionService = agencyRolePermissionService;
            _overrideStore = overrideStore;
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
            Task<EmployeePermissionResolutionResult> loadTask;
            lock (_sync)
            {
                if (_requestCache.TryGetValue(cacheKey, out var cached))
                    return cached;

                if (!_inflight.TryGetValue(cacheKey, out loadTask!))
                {
                    loadTask = ResolveAndMemoizeAsync(cacheKey, agencyId, employeeUserId, cancellationToken);
                    _inflight[cacheKey] = loadTask;
                }
            }

            return await loadTask.ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void Invalidate(int agencyId, int employeeUserId)
        {
            lock (_sync)
            {
                _requestCache.Remove((agencyId, employeeUserId));
            }
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Loads permissions once per request key and stores only a successful employee result.
        /// </summary>
        private async Task<EmployeePermissionResolutionResult> ResolveAndMemoizeAsync(
            (int AgencyId, int UserId) cacheKey,
            int agencyId,
            int employeeUserId,
            CancellationToken cancellationToken)
        {
            try
            {
                var result = await ResolveCoreAsync(agencyId, employeeUserId, cancellationToken).ConfigureAwait(false);
                if (result.EmployeeFound)
                {
                    lock (_sync)
                    {
                        _requestCache[cacheKey] = result;
                    }
                }

                return result;
            }
            finally
            {
                lock (_sync)
                {
                    _inflight.Remove(cacheKey);
                }
            }
        }

        /// <summary>
        /// Loads Master membership, then the tenant assignment, grants, and overrides, then calculates effective permissions.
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

            var assignment = await _agencyUserRoleService
                .GetAssignedRoleAsync(employeeUserId)
                .ConfigureAwait(false);

            IReadOnlyList<string> storedGrants = [];
            IReadOnlyList<EmployeePermissionOverrideDto> storedOverrides = [];
            if (assignment != null && !assignment.RoleIsMissing && !assignment.RoleIsDeleted)
            {
                var rolePermissions = await _agencyRolePermissionService
                    .GetRolePermissionsAsync(assignment.RoleId)
                    .ConfigureAwait(false);
                storedGrants = rolePermissions?.GrantedPermissionCodes ?? [];
                storedOverrides = await _overrideStore.GetOverridesAsync(employeeUserId).ConfigureAwait(false);
            }
            else if (assignment != null)
            {
                storedOverrides = await _overrideStore.GetOverridesAsync(employeeUserId).ConfigureAwait(false);
            }

            return EmployeePermissionResolutionResult.Found(
                EmployeePermissionCalculator.Calculate(employee, assignment, storedGrants, storedOverrides));
        }
        #endregion
    }
}
