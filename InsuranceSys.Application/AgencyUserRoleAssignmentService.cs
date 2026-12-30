using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Coordinates Master employee checks with tenant role assignment writes.
    /// </summary>
    public sealed class AgencyUserRoleAssignmentService : IAgencyUserRoleAssignmentService
    {
        private readonly ISubUsersService _subUsersService;
        private readonly IAgencyUserRoleService _agencyUserRoleService;
        private readonly IAgencyRolePermissionService _agencyRolePermissionService;
        private readonly IEmployeePermissionOverrideStore _overrideStore;
        private readonly IPermissionCacheInvalidator _permissionCacheInvalidator;
        private readonly IEmployeePermissionResolver _permissionResolver;

        /// <summary>
        /// Creates the orchestrator with the Master employee service and the tenant assignment service.
        /// </summary>
        public AgencyUserRoleAssignmentService(
            ISubUsersService subUsersService,
            IAgencyUserRoleService agencyUserRoleService,
            IAgencyRolePermissionService agencyRolePermissionService,
            IEmployeePermissionOverrideStore overrideStore,
            IPermissionCacheInvalidator permissionCacheInvalidator,
            IEmployeePermissionResolver permissionResolver)
        {
            _subUsersService = subUsersService;
            _agencyUserRoleService = agencyUserRoleService;
            _agencyRolePermissionService = agencyRolePermissionService;
            _overrideStore = overrideStore;
            _permissionCacheInvalidator = permissionCacheInvalidator;
            _permissionResolver = permissionResolver;
        }

        #region Public Methods
        /// <summary>
        /// Loads dropdown roles and the current assignment for one employee.
        /// </summary>
        public async Task<(IReadOnlyList<AgencyRoleLookupDto> AvailableRoles, AgencyUserRoleDto? CurrentAssignment)> GetFormAssignmentAsync(int? userId)
        {
            var availableRoles = await _agencyUserRoleService.GetAvailableRolesAsync().ConfigureAwait(false);
            if (userId is not > 0)
                return (availableRoles, null);

            var current = await _agencyUserRoleService.GetAssignedRoleAsync(userId.Value).ConfigureAwait(false);
            return (availableRoles, current);
        }

        /// <summary>
        /// Validates Master membership, then writes the tenant assignment.
        /// </summary>
        public async Task<AgencyUserRoleAssignmentResult> AssignForEmployeeAsync(
            int agencyId,
            int actorUserId,
            AgencyUserRoleAssignmentDto dto)
        {
            var eligibility = await ValidateEmployeeAsync(agencyId, actorUserId, dto.UserId).ConfigureAwait(false);
            if (eligibility != null)
                return eligibility;

            dto.ActorUserId = actorUserId;
            var retentionError = await ValidateRetainedOverridesAsync(dto).ConfigureAwait(false);
            if (retentionError != null)
                return retentionError;

            var previous = await _agencyUserRoleService.GetAssignedRoleAsync(dto.UserId).ConfigureAwait(false);
            var result = await _agencyUserRoleService.AssignRoleAsync(dto).ConfigureAwait(false);
            await InvalidateAssignmentIfCommittedAsync(agencyId, dto.UserId, previous, result).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Validates Master membership, then removes the tenant assignment.
        /// </summary>
        public async Task<AgencyUserRoleAssignmentResult> RemoveForEmployeeAsync(
            int agencyId,
            int actorUserId,
            int userId,
            byte[]? originalRowVersion,
            bool originallyAssigned)
        {
            var eligibility = await ValidateEmployeeAsync(agencyId, actorUserId, userId).ConfigureAwait(false);
            if (eligibility != null)
                return eligibility;

            var previous = await _agencyUserRoleService.GetAssignedRoleAsync(userId).ConfigureAwait(false);
            var result = await _agencyUserRoleService
                .RemoveRoleAsync(userId, actorUserId, originalRowVersion, originallyAssigned)
                .ConfigureAwait(false);
            await InvalidateAssignmentIfCommittedAsync(agencyId, userId, previous, result).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Removes the mapping only after Master confirms the employee is deleted in this agency.
        /// </summary>
        public async Task<AgencyUserRoleAssignmentResult> CleanupDeletedEmployeeAsync(int agencyId, int actorUserId, int userId)
        {
            if (agencyId <= 0 || actorUserId <= 0 || userId <= 0)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRequest, userId);

            var employee = await _subUsersService.GetEmployeeMembershipAsync(userId, agencyId).ConfigureAwait(false);
            if (employee == null)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidMembership, userId);

            if (!employee.IsDeleted || !employee.IsSubUser || employee.Role != (int)Roles.Agent)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidEmployee, userId);

            var current = await _agencyUserRoleService.GetAssignedRoleAsync(userId).ConfigureAwait(false);
            if (current == null)
            {
                _permissionResolver.Invalidate(agencyId, userId);
                await _permissionCacheInvalidator
                    .AfterEmployeeCommittedAsync(agencyId, userId, previousAssignment: null)
                    .ConfigureAwait(false);
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.Unchanged, userId);
            }

            var result = await _agencyUserRoleService
                .RemoveRoleAsync(
                    userId,
                    actorUserId,
                    current.RowVersion,
                    originallyAssigned: true,
                    DomainConstants.AgencyUserRoles.EmployeeDeletedReason)
                .ConfigureAwait(false);
            await InvalidateAssignmentIfCommittedAsync(agencyId, userId, current, result).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Clears mappings that no longer belong to a live employee of this agency.
        /// </summary>
        public async Task<int> ReconcileStaleMappingsAsync(int agencyId, int actorUserId, int? roleId = null)
        {
            if (agencyId <= 0 || actorUserId <= 0)
                return 0;

            IReadOnlyList<int> userIds;
            if (roleId is > 0)
            {
                userIds = await _agencyUserRoleService.GetAssignedUserIdsAsync(roleId.Value).ConfigureAwait(false);
            }
            else
            {
                return 0;
            }

            if (userIds.Count == 0)
                return 0;

            var memberships = await _subUsersService.GetEmployeeMembershipsAsync(userIds, agencyId).ConfigureAwait(false);
            var membershipById = memberships.ToDictionary(item => item.UserId);
            var removed = 0;

            foreach (var userId in userIds)
            {
                membershipById.TryGetValue(userId, out var membership);
                var stale = membership == null
                    || membership.IsDeleted
                    || !membership.IsSubUser
                    || membership.Role != (int)Roles.Agent
                    || membership.AgencyId != agencyId;

                if (!stale)
                    continue;

                var cleanup = await CleanupDeletedEmployeeIfPossibleAsync(agencyId, actorUserId, userId, membership).ConfigureAwait(false);
                if (cleanup)
                    removed++;
            }

            return removed;
        }

        /// <summary>
        /// Adds assigned role names to one grid page. A failed lookup is marked Unavailable.
        /// </summary>
        public async Task EnrichSubUserGridAsync(IList<Dictionary<string, object>> rows)
        {
            if (rows == null || rows.Count == 0)
                return;

            var userIds = rows
                .Select(ReadUserId)
                .Where(id => id > 0)
                .Distinct()
                .ToArray();

            if (userIds.Length == 0)
                return;

            IReadOnlyList<AgencyUserRoleDto> assignments;
            try
            {
                assignments = await _agencyUserRoleService.GetAssignedRolesByUserIdsAsync(userIds).ConfigureAwait(false);
            }
            catch (Exception)
            {
                foreach (var row in rows)
                    MarkLookupFailed(row);
                throw;
            }

            var byUserId = assignments.ToDictionary(item => item.UserId);
            foreach (var row in rows)
            {
                var userId = ReadUserId(row);
                row["AssignmentLookupFailed"] = false;
                if (userId > 0 && byUserId.TryGetValue(userId, out var assignment))
                {
                    row["AssignedRoleId"] = assignment.RoleId;
                    row["AssignedRoleName"] = assignment.RoleName;
                    row["AssignedRoleIsActive"] = assignment.RoleIsActive && !assignment.RoleIsDeleted;
                    row["AssignedRoleDisplay"] = assignment.RoleIsActive && !assignment.RoleIsDeleted
                        ? assignment.RoleName
                        : assignment.RoleName + DomainConstants.SubUserMapping.InactiveLabelSuffix;
                    row["CanCustomizePermissions"] = !assignment.RoleIsDeleted;
                }
                else
                {
                    row["AssignedRoleId"] = 0;
                    row["AssignedRoleName"] = DomainConstants.AgencyUserRoles.UnassignedLabel;
                    row["AssignedRoleIsActive"] = true;
                    row["AssignedRoleDisplay"] = DomainConstants.AgencyUserRoles.UnassignedLabel;
                    row["CanCustomizePermissions"] = false;
                }
            }
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Rejects admin targets, the caller's own account, deleted employees, and cross-agency ids.
        /// </summary>
        private async Task<AgencyUserRoleAssignmentResult?> ValidateEmployeeAsync(int agencyId, int actorUserId, int userId)
        {
            if (agencyId <= 0 || actorUserId <= 0 || userId <= 0)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRequest, userId);

            if (userId == actorUserId)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidEmployee, userId);

            var employee = await _subUsersService.GetEmployeeMembershipAsync(userId, agencyId).ConfigureAwait(false);
            if (employee == null || employee.AgencyId != agencyId)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidMembership, userId);

            if (employee.IsDeleted
                || !employee.IsSubUser
                || employee.Role != (int)Roles.Agent)
            {
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidEmployee, userId);
            }

            return null;
        }

        /// <summary>
        /// Removes a stale mapping after confirming the Master row is gone, deleted, or outside this agency.
        /// </summary>
        private async Task<bool> CleanupDeletedEmployeeIfPossibleAsync(
            int agencyId,
            int actorUserId,
            int userId,
            AssignableEmployeeDto? membership)
        {
            if (membership is { IsDeleted: true, IsSubUser: true } && membership.Role == (int)Roles.Agent)
            {
                var cleanup = await CleanupDeletedEmployeeAsync(agencyId, actorUserId, userId).ConfigureAwait(false);
                return cleanup.Succeeded;
            }

            var current = await _agencyUserRoleService.GetAssignedRoleAsync(userId).ConfigureAwait(false);
            if (current == null)
                return true;

            var removed = await _agencyUserRoleService
                .RemoveRoleAsync(
                    userId,
                    actorUserId,
                    current.RowVersion,
                    originallyAssigned: true,
                    DomainConstants.AgencyUserRoles.StaleMappingReason)
                .ConfigureAwait(false);
            await InvalidateAssignmentIfCommittedAsync(agencyId, userId, current, removed).ConfigureAwait(false);
            return removed.Succeeded;
        }

        /// <summary>
        /// Clears request and shared employee snapshots after a committed assignment change.
        /// Unchanged, rejected, and conflicting writes publish nothing.
        /// </summary>
        private async Task InvalidateAssignmentIfCommittedAsync(
            int agencyId,
            int userId,
            AgencyUserRoleDto? previous,
            AgencyUserRoleAssignmentResult result)
        {
            if (result.Status is not (AgencyUserRoleAssignmentStatus.Assigned
                or AgencyUserRoleAssignmentStatus.Reassigned
                or AgencyUserRoleAssignmentStatus.Removed))
            {
                return;
            }

            _permissionResolver.Invalidate(agencyId, userId);
            await _permissionCacheInvalidator
                .AfterEmployeeCommittedAsync(agencyId, userId, previous)
                .ConfigureAwait(false);
        }

        /// <summary>Reads UserId from a DataTables row.</summary>
        private static int ReadUserId(Dictionary<string, object> row)
        {
            if (!row.TryGetValue("UserId", out var value) || value == null)
                return 0;

            return int.TryParse(Convert.ToString(value), out var userId) ? userId : 0;
        }

        /// <summary>
        /// Rejects retained overrides that are unknown or missing prerequisites on the new role.
        /// </summary>
        private async Task<AgencyUserRoleAssignmentResult?> ValidateRetainedOverridesAsync(AgencyUserRoleAssignmentDto dto)
        {
            if (dto.ClearOverrides || dto.RetainedOverrideCodes == null || dto.RetainedOverrideCodes.Count == 0)
                return null;

            var stored = await _overrideStore.GetOverridesAsync(dto.UserId).ConfigureAwait(false);
            var storedByCode = stored.ToDictionary(item => item.PermissionCode, StringComparer.OrdinalIgnoreCase);
            var intended = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            foreach (var code in dto.RetainedOverrideCodes)
            {
                if (!InsuranceSys.Domain.Permissions.PermissionCatalog.TryGetPermission(code, out var definition)
                    || !storedByCode.TryGetValue(definition.Code, out var current)
                    || !intended.TryAdd(definition.Code, current.State == InsuranceSys.Domain.Enums.EmployeePermissionOverrideState.Allow))
                {
                    return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRequest, dto.UserId);
                }
            }

            var rolePermissions = await _agencyRolePermissionService.GetRolePermissionsAsync(dto.RoleId).ConfigureAwait(false);
            var grants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var code in rolePermissions?.GrantedPermissionCodes ?? [])
            {
                if (InsuranceSys.Domain.Permissions.PermissionCatalog.TryGetPermission(code, out var definition))
                    grants.Add(definition.Code);
            }

            var missing = EmployeePermissionCalculator.FindUnresolvedAllowDependencies(grants, intended);
            if (missing.Count > 0)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRequest, dto.UserId);

            return null;
        }

        /// <summary>Marks a grid row so the listing does not treat a lookup failure as Unassigned.</summary>
        private static void MarkLookupFailed(Dictionary<string, object> row)
        {
            row["AssignmentLookupFailed"] = true;
            row["AssignedRoleId"] = 0;
            row["AssignedRoleName"] = DomainConstants.AgencyUserRoles.UnavailableLabel;
            row["AssignedRoleIsActive"] = false;
            row["AssignedRoleDisplay"] = DomainConstants.AgencyUserRoles.UnavailableLabel;
            row["CanCustomizePermissions"] = false;
        }
        #endregion
    }
}
