using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Coordinates Master employee checks with tenant override reads and writes.
    /// </summary>
    public sealed class EmployeePermissionOverrideService : IEmployeePermissionOverrideService
    {
        private readonly ISubUsersService _subUsersService;
        private readonly IAgencyUserRoleService _agencyUserRoleService;
        private readonly IAgencyRolePermissionService _agencyRolePermissionService;
        private readonly IEmployeePermissionOverrideStore _overrideStore;
        private readonly IEmployeePermissionResolver _permissionResolver;
        private readonly IPermissionCacheInvalidator _permissionCacheInvalidator;

        /// <summary>
        /// Creates the orchestrator with Master membership, tenant assignment, grants, overrides, and the shared resolver.
        /// </summary>
        public EmployeePermissionOverrideService(
            ISubUsersService subUsersService,
            IAgencyUserRoleService agencyUserRoleService,
            IAgencyRolePermissionService agencyRolePermissionService,
            IEmployeePermissionOverrideStore overrideStore,
            IEmployeePermissionResolver permissionResolver,
            IPermissionCacheInvalidator permissionCacheInvalidator)
        {
            _subUsersService = subUsersService;
            _agencyUserRoleService = agencyUserRoleService;
            _agencyRolePermissionService = agencyRolePermissionService;
            _overrideStore = overrideStore;
            _permissionResolver = permissionResolver;
            _permissionCacheInvalidator = permissionCacheInvalidator;
        }

        #region Public Methods
        /// <inheritdoc />
        public async Task<EmployeePermissionConfigurationDto?> GetEmployeeOverridesAsync(
            int agencyId,
            int employeeUserId,
            CancellationToken cancellationToken = default)
        {
            var employee = await LoadEligibleMembershipAsync(agencyId, employeeUserId, actorUserId: null).ConfigureAwait(false);
            if (employee == null)
                return null;

            var resolution = await _permissionResolver.ResolveAsync(agencyId, employeeUserId, cancellationToken).ConfigureAwait(false);
            if (!resolution.EmployeeFound || resolution.Permissions == null)
                return null;

            var assignment = await _agencyUserRoleService.GetAssignedRoleAsync(employeeUserId).ConfigureAwait(false);
            var overrides = assignment == null
                ? []
                : await _overrideStore.GetOverridesAsync(employeeUserId).ConfigureAwait(false);

            var roleActive = assignment != null && assignment.RoleIsActive && !assignment.RoleIsDeleted && !assignment.RoleIsMissing;
            var canEdit = employee.IsActive && assignment != null && roleActive;
            var canReset = assignment != null && !assignment.RoleIsMissing && overrides.Count > 0;

            return new EmployeePermissionConfigurationDto
            {
                UserId = employee.UserId,
                EmployeeDisplayName = employee.DisplayName,
                Username = employee.Username,
                EmployeeIsActive = employee.IsActive,
                AssignedRoleId = assignment?.RoleId,
                AssignedRoleName = resolution.Permissions.AssignedRoleName,
                AssignedRoleIsActive = roleActive,
                CanEdit = canEdit,
                CanReset = canReset,
                AssignmentRowVersion = assignment?.RowVersion ?? [],
                RoleRowVersion = assignment?.RoleRowVersion ?? [],
                OverrideRevision = assignment?.OverrideRevision ?? 0,
                CatalogueVersion = PermissionCatalog.Version,
                Overrides = overrides,
                Permissions = resolution.Permissions
            };
        }

        /// <inheritdoc />
        public async Task<EmployeePermissionOverrideResult> SaveEmployeeOverridesAsync(
            int agencyId,
            int actorUserId,
            SaveEmployeePermissionOverridesDto dto,
            CancellationToken cancellationToken = default)
        {
            var validation = await ValidateWriteAsync(agencyId, actorUserId, dto, requireEditable: true, cancellationToken)
                .ConfigureAwait(false);
            if (validation.Error != null)
                return validation.Error;

            if (!TryBuildIntendedOverrides(dto, validation.StoredOverrides, out var intended, out var obsolete, out var error))
                return error!;

            if (intended.Count == 0 && validation.StoredOverrides.Count > 0 && !dto.ConfirmResetAll)
            {
                return new EmployeePermissionOverrideResult(
                    EmployeePermissionOverrideStatus.InvalidRequest,
                    message: DomainConstants.EmployeePermissionOverrides.ResetAllRequired);
            }

            var roleGrants = validation.RoleGrants;
            var missing = EmployeePermissionCalculator.FindUnresolvedAllowDependencies(roleGrants, intended);
            if (missing.Count > 0)
            {
                return new EmployeePermissionOverrideResult(
                    EmployeePermissionOverrideStatus.DependencyError,
                    message: string.Format(DomainConstants.EmployeePermissionOverrides.MissingDependencies, string.Join(" ", missing)));
            }

            dto.ActorUserId = actorUserId;
            var previous = await _agencyUserRoleService.GetAssignedRoleAsync(dto.EmployeeUserId).ConfigureAwait(false);
            var result = await _overrideStore.SaveOverridesAsync(dto, intended, obsolete).ConfigureAwait(false);
            await InvalidateOverridesIfCommittedAsync(agencyId, dto.EmployeeUserId, previous, result).ConfigureAwait(false);
            return await RefreshResultAsync(agencyId, dto.EmployeeUserId, result, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EmployeePermissionOverrideResult> ResetEmployeeOverridesAsync(
            int agencyId,
            int actorUserId,
            SaveEmployeePermissionOverridesDto dto,
            CancellationToken cancellationToken = default)
        {
            if (!dto.ConfirmResetAll)
            {
                return new EmployeePermissionOverrideResult(
                    EmployeePermissionOverrideStatus.InvalidRequest,
                    message: DomainConstants.EmployeePermissionOverrides.ResetAllRequired);
            }

            var validation = await ValidateWriteAsync(agencyId, actorUserId, dto, requireEditable: false, cancellationToken)
                .ConfigureAwait(false);
            if (validation.Error != null)
                return validation.Error;

            dto.ActorUserId = actorUserId;
            dto.Overrides = [];
            var previous = await _agencyUserRoleService.GetAssignedRoleAsync(dto.EmployeeUserId).ConfigureAwait(false);
            var result = await _overrideStore.ResetOverridesAsync(dto).ConfigureAwait(false);
            await InvalidateOverridesIfCommittedAsync(agencyId, dto.EmployeeUserId, previous, result).ConfigureAwait(false);
            return await RefreshResultAsync(agencyId, dto.EmployeeUserId, result, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> CountOverridesAsync(int userId)
        {
            if (userId <= 0)
                return 0;

            var overrides = await _overrideStore.GetOverridesAsync(userId).ConfigureAwait(false);
            return overrides.Count;
        }
        #endregion

        #region Private Helpers
        private async Task<AssignableEmployeeDto?> LoadEligibleMembershipAsync(int agencyId, int employeeUserId, int? actorUserId)
        {
            if (agencyId <= 0 || employeeUserId <= 0)
                return null;

            if (actorUserId is > 0 && employeeUserId == actorUserId)
                return null;

            var employee = await _subUsersService.GetEmployeeMembershipAsync(employeeUserId, agencyId).ConfigureAwait(false);
            if (employee == null
                || employee.AgencyId != agencyId
                || employee.IsDeleted
                || !employee.IsSubUser
                || employee.Role != (int)Roles.Agent)
            {
                return null;
            }

            return employee;
        }

        private async Task<(EmployeePermissionOverrideResult? Error, IReadOnlyList<EmployeePermissionOverrideDto> StoredOverrides, HashSet<string> RoleGrants)> ValidateWriteAsync(
            int agencyId,
            int actorUserId,
            SaveEmployeePermissionOverridesDto dto,
            bool requireEditable,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (dto.EmployeeUserId <= 0
                || dto.RoleId <= 0
                || dto.AssignmentRowVersion is not { Length: DomainConstants.AgencyRoles.RowVersionLength }
                || dto.RoleRowVersion is not { Length: DomainConstants.AgencyRoles.RowVersionLength })
            {
                return (Invalid(EmployeePermissionOverrideStatus.InvalidRequest), [], []);
            }

            if (string.IsNullOrWhiteSpace(dto.CatalogueVersion)
                || !string.Equals(dto.CatalogueVersion.Trim(), PermissionCatalog.Version, StringComparison.Ordinal))
            {
                return (Invalid(EmployeePermissionOverrideStatus.StaleCatalogue, DomainConstants.EmployeePermissionOverrides.CatalogChanged), [], []);
            }

            var employee = await LoadEligibleMembershipAsync(agencyId, dto.EmployeeUserId, actorUserId).ConfigureAwait(false);
            if (employee == null)
                return (Invalid(EmployeePermissionOverrideStatus.MissingEmployee, DomainConstants.EmployeePermissionOverrides.InvalidTarget), [], []);

            if (requireEditable && !employee.IsActive)
                return (Invalid(EmployeePermissionOverrideStatus.IneligibleEmployee, DomainConstants.EmployeePermissionOverrides.InactiveReadOnly), [], []);

            var assignment = await _agencyUserRoleService.GetAssignedRoleAsync(dto.EmployeeUserId).ConfigureAwait(false);
            if (assignment == null)
                return (Invalid(EmployeePermissionOverrideStatus.MissingAssignment), [], []);

            if (assignment.RoleId != dto.RoleId)
                return (Invalid(EmployeePermissionOverrideStatus.StaleAssignment, DomainConstants.EmployeePermissionOverrides.ConcurrencyConflict), [], []);

            if (assignment.RoleIsMissing || assignment.RoleIsDeleted)
                return (Invalid(EmployeePermissionOverrideStatus.InactiveRole), [], []);

            if (requireEditable && !assignment.RoleIsActive)
                return (Invalid(EmployeePermissionOverrideStatus.InactiveRole, DomainConstants.EmployeePermissionOverrides.InactiveReadOnly), [], []);

            var rolePermissions = await _agencyRolePermissionService.GetRolePermissionsAsync(assignment.RoleId).ConfigureAwait(false);
            var grants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var code in rolePermissions?.GrantedPermissionCodes ?? [])
            {
                if (PermissionCatalog.TryGetPermission(code, out var definition))
                    grants.Add(definition.Code);
            }

            var stored = await _overrideStore.GetOverridesAsync(dto.EmployeeUserId).ConfigureAwait(false);
            return (null, stored, grants);
        }

        private static bool TryBuildIntendedOverrides(
            SaveEmployeePermissionOverridesDto dto,
            IReadOnlyList<EmployeePermissionOverrideDto> storedOverrides,
            out Dictionary<string, bool> intended,
            out List<string> obsolete,
            out EmployeePermissionOverrideResult? error)
        {
            intended = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            obsolete = [];
            error = null;

            if (dto.Overrides is null || dto.OriginalOverrideCodes is null || dto.RestoredToInherit is null)
            {
                error = Invalid(EmployeePermissionOverrideStatus.InvalidRequest);
                return false;
            }

            if (dto.Overrides.Count > PermissionCatalog.AllPermissions.Count)
            {
                error = Invalid(EmployeePermissionOverrideStatus.InvalidSelection, DomainConstants.EmployeePermissionOverrides.InvalidSelection);
                return false;
            }

            var storedRecognized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in storedOverrides)
            {
                if (PermissionCatalog.TryGetPermission(item.PermissionCode, out var definition))
                    storedRecognized.Add(definition.Code);
                else
                    obsolete.Add(item.PermissionCode);
            }

            var original = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var code in dto.OriginalOverrideCodes)
            {
                if (!PermissionCatalog.TryGetPermission(code, out var definition) || !original.Add(definition.Code))
                {
                    error = Invalid(EmployeePermissionOverrideStatus.InvalidRequest);
                    return false;
                }
            }

            if (!original.SetEquals(storedRecognized))
            {
                error = Invalid(EmployeePermissionOverrideStatus.StaleOverride, DomainConstants.EmployeePermissionOverrides.ConcurrencyConflict);
                return false;
            }

            var restored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var code in dto.RestoredToInherit)
            {
                if (!PermissionCatalog.TryGetPermission(code, out var definition) || !restored.Add(definition.Code))
                {
                    error = Invalid(EmployeePermissionOverrideStatus.InvalidRequest);
                    return false;
                }
            }

            foreach (var change in dto.Overrides)
            {
                if (change.State is not (EmployeePermissionOverrideState.Allow or EmployeePermissionOverrideState.Deny)
                    || !PermissionCatalog.TryGetPermission(change.PermissionCode, out var definition)
                    || !intended.TryAdd(definition.Code, change.State == EmployeePermissionOverrideState.Allow))
                {
                    error = Invalid(EmployeePermissionOverrideStatus.InvalidSelection, DomainConstants.EmployeePermissionOverrides.InvalidSelection);
                    return false;
                }
            }

            foreach (var code in restored)
            {
                if (intended.ContainsKey(code) || !storedRecognized.Contains(code))
                {
                    error = Invalid(EmployeePermissionOverrideStatus.InvalidRequest);
                    return false;
                }
            }

            foreach (var code in storedRecognized)
            {
                if (!intended.ContainsKey(code) && !restored.Contains(code))
                {
                    error = Invalid(EmployeePermissionOverrideStatus.InvalidRequest);
                    return false;
                }
            }

            return true;
        }

        private async Task<EmployeePermissionOverrideResult> RefreshResultAsync(
            int agencyId,
            int employeeUserId,
            EmployeePermissionOverrideResult result,
            CancellationToken cancellationToken)
        {
            if (!result.Succeeded)
                return result;

            _permissionResolver.Invalidate(agencyId, employeeUserId);
            var resolution = await _permissionResolver.ResolveAsync(agencyId, employeeUserId, cancellationToken).ConfigureAwait(false);
            return new EmployeePermissionOverrideResult(
                result.Status,
                result.AllowedCount,
                result.DeniedCount,
                result.InheritedCount,
                result.OverrideRevision,
                result.AssignmentRowVersion,
                result.RoleRowVersion,
                resolution.Permissions,
                result.Message);
        }

        /// <summary>
        /// Evicts employee override snapshots only after a committed save or reset.
        /// </summary>
        private async Task InvalidateOverridesIfCommittedAsync(
            int agencyId,
            int employeeUserId,
            AgencyUserRoleDto? previous,
            EmployeePermissionOverrideResult result)
        {
            if (result.Status is not (EmployeePermissionOverrideStatus.Success or EmployeePermissionOverrideStatus.Reset))
                return;

            await _permissionCacheInvalidator
                .AfterEmployeeOverridesCommittedAsync(agencyId, employeeUserId, previous)
                .ConfigureAwait(false);
        }

        private static EmployeePermissionOverrideResult Invalid(
            EmployeePermissionOverrideStatus status,
            string? message = null)
        {
            return new EmployeePermissionOverrideResult(
                status,
                message: message ?? DomainConstants.EmployeePermissionOverrides.InvalidRequest);
        }
        #endregion
    }
}
