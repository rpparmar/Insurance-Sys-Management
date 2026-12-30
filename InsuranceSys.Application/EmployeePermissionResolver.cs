using System.Collections.Frozen;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Calculates employee permissions from Master identity and the current tenant role assignment.
    /// Calculated results are not persisted. Employee overrides are reserved for a later phase.
    /// </summary>
    public sealed class EmployeePermissionResolver : IEmployeePermissionResolver
    {
        private readonly ISubUsersService _subUsersService;
        private readonly IAgencyUserRoleService _agencyUserRoleService;
        private readonly Dictionary<(int AgencyId, int UserId), EmployeePermissionResolutionResult> _requestCache = [];

        /// <summary>
        /// Creates the resolver with Master employee lookup and tenant assignment reads.
        /// </summary>
        public EmployeePermissionResolver(
            ISubUsersService subUsersService,
            IAgencyUserRoleService agencyUserRoleService)
        {
            _subUsersService = subUsersService;
            _agencyUserRoleService = agencyUserRoleService;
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
            _requestCache[cacheKey] = result;
            return result;
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Loads Master membership, then the tenant assignment snapshot, then calculates effective permissions.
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

            var snapshot = await _agencyUserRoleService
                .GetEmployeeRolePermissionSnapshotAsync(employeeUserId)
                .ConfigureAwait(false);

            return EmployeePermissionResolutionResult.Found(BuildPermissions(employee, snapshot));
        }

        /// <summary>
        /// Applies eligibility, catalogue matching, and dependency rules to one employee snapshot.
        /// </summary>
        private static EmployeeEffectivePermissions BuildPermissions(
            AssignableEmployeeDto employee,
            EmployeeRolePermissionSnapshotDto snapshot)
        {
            var warnings = new List<string>();
            var recognizedGrants = RecognizeGrants(snapshot.GrantedPermissionCodes, warnings);
            var configured = recognizedGrants.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

            var roleUnavailable = snapshot.HasAssignment && (snapshot.RoleIsMissing || snapshot.RoleIsDeleted);
            var roleInactive = snapshot.HasAssignment && !roleUnavailable && !snapshot.RoleIsActive;
            var unassigned = !snapshot.HasAssignment;
            var employeeInactive = !employee.IsActive;
            var eligibilityFailed = employeeInactive || unassigned || roleInactive || roleUnavailable;

            if (employeeInactive)
                warnings.Add(DomainConstants.EmployeePermissions.InactiveEmployeeWarning);
            if (unassigned)
                warnings.Add(DomainConstants.EmployeePermissions.UnassignedWarning);
            if (roleInactive)
                warnings.Add(DomainConstants.EmployeePermissions.InactiveRoleWarning);
            if (roleUnavailable)
                warnings.Add(DomainConstants.EmployeePermissions.UnavailableRoleWarning);

            var details = new List<EmployeePermissionDetail>(PermissionCatalog.AllPermissions.Count);
            var effectiveCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hasMissingDependencies = false;
            var roleName = ResolveRoleDisplayName(snapshot, unassigned, roleUnavailable);

            foreach (var permission in PermissionCatalog.AllPermissions)
            {
                var grantedByRole = configured.Contains(permission.Code);
                var missingPrerequisites = grantedByRole
                    ? FindMissingPrerequisites(permission.Code, configured)
                    : [];

                if (missingPrerequisites.Count > 0)
                    hasMissingDependencies = true;

                var isEffective = !eligibilityFailed && grantedByRole && missingPrerequisites.Count == 0;
                if (isEffective)
                    effectiveCodes.Add(permission.Code);

                details.Add(new EmployeePermissionDetail
                {
                    PermissionCode = permission.Code,
                    IsGrantedByRole = grantedByRole,
                    IsEffective = isEffective,
                    Availability = ResolveAvailability(grantedByRole, isEffective),
                    PermissionSource = grantedByRole
                        ? DomainConstants.EmployeePermissions.InheritedFromRole
                        : DomainConstants.EmployeePermissions.NoPermissionSource,
                    Explanation = BuildExplanation(
                        grantedByRole,
                        isEffective,
                        roleName,
                        employeeInactive,
                        unassigned,
                        roleInactive,
                        roleUnavailable,
                        missingPrerequisites),
                    MissingPrerequisites = missingPrerequisites
                });
            }

            if (hasMissingDependencies)
                warnings.Add(DomainConstants.EmployeePermissions.MissingDependencyWarning);

            return new EmployeeEffectivePermissions
            {
                UserId = employee.UserId,
                EmployeeDisplayName = employee.DisplayName,
                Username = employee.Username,
                EmployeeIsActive = employee.IsActive,
                AssignedRoleId = snapshot.HasAssignment ? snapshot.RoleId : null,
                AssignedRoleName = roleName,
                AssignedRoleIsActive = snapshot.HasAssignment && !roleUnavailable && snapshot.RoleIsActive,
                HasManageableRole = snapshot.HasAssignment && !roleUnavailable && snapshot.RoleId is > 0,
                ResolutionStatus = ResolveStatus(
                    employeeInactive,
                    unassigned,
                    roleInactive,
                    roleUnavailable,
                    hasMissingDependencies || warnings.Contains(DomainConstants.EmployeePermissions.ObsoletePermissionWarning)),
                ConfiguredRolePermissions = configured,
                EffectivePermissions = effectiveCodes.ToFrozenSet(StringComparer.OrdinalIgnoreCase),
                PermissionDetails = details,
                ResolutionWarnings = warnings
            };
        }

        /// <summary>
        /// Keeps catalogue codes and records a warning when historical grants are no longer registered.
        /// </summary>
        private static HashSet<string> RecognizeGrants(IReadOnlyList<string> storedCodes, List<string> warnings)
        {
            var recognized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hasObsolete = false;
            foreach (var code in storedCodes)
            {
                if (PermissionCatalog.TryGetPermission(code, out var definition))
                    recognized.Add(definition.Code);
                else
                    hasObsolete = true;
            }

            if (hasObsolete)
                warnings.Add(DomainConstants.EmployeePermissions.ObsoletePermissionWarning);

            return recognized;
        }

        /// <summary>
        /// Returns catalogue display names of transitive prerequisites that the role does not grant.
        /// </summary>
        private static IReadOnlyList<string> FindMissingPrerequisites(string permissionCode, FrozenSet<string> configured)
        {
            var missing = new List<string>();
            foreach (var required in PermissionDependencyResolver.GetTransitivePrerequisites(permissionCode))
            {
                if (configured.Contains(required))
                    continue;

                missing.Add(PermissionCatalog.TryGetPermission(required, out var definition)
                    ? definition.DisplayName
                    : required);
            }

            return missing;
        }

        /// <summary>
        /// Chooses the primary status while warnings still list every eligibility issue.
        /// </summary>
        private static EmployeePermissionResolutionStatus ResolveStatus(
            bool employeeInactive,
            bool unassigned,
            bool roleInactive,
            bool roleUnavailable,
            bool invalidConfiguration)
        {
            if (roleUnavailable)
                return EmployeePermissionResolutionStatus.RoleUnavailable;
            if (employeeInactive)
                return EmployeePermissionResolutionStatus.EmployeeInactive;
            if (roleInactive)
                return EmployeePermissionResolutionStatus.RoleInactive;
            if (unassigned)
                return EmployeePermissionResolutionStatus.Unassigned;
            if (invalidConfiguration)
                return EmployeePermissionResolutionStatus.InvalidConfiguration;

            return EmployeePermissionResolutionStatus.Eligible;
        }

        /// <summary>Maps grant and effectiveness onto the preview availability state.</summary>
        private static EmployeePermissionAvailability ResolveAvailability(bool grantedByRole, bool isEffective)
        {
            if (isEffective)
                return EmployeePermissionAvailability.Granted;
            if (grantedByRole)
                return EmployeePermissionAvailability.Unavailable;
            return EmployeePermissionAvailability.NotGranted;
        }

        /// <summary>Builds the assigned-role label shown on the preview.</summary>
        private static string ResolveRoleDisplayName(
            EmployeeRolePermissionSnapshotDto snapshot,
            bool unassigned,
            bool roleUnavailable)
        {
            if (unassigned)
                return DomainConstants.AgencyUserRoles.UnassignedLabel;
            if (roleUnavailable)
                return DomainConstants.AgencyUserRoles.UnavailableLabel;
            return string.IsNullOrWhiteSpace(snapshot.RoleName)
                ? DomainConstants.AgencyUserRoles.UnknownRoleSnapshot
                : snapshot.RoleName;
        }

        /// <summary>
        /// Builds a human-readable explanation using catalogue display names rather than permission codes.
        /// </summary>
        private static string BuildExplanation(
            bool grantedByRole,
            bool isEffective,
            string roleName,
            bool employeeInactive,
            bool unassigned,
            bool roleInactive,
            bool roleUnavailable,
            IReadOnlyList<string> missingPrerequisites)
        {
            if (isEffective)
                return string.Format(DomainConstants.EmployeePermissions.GrantedThroughRole, roleName);

            if (unassigned)
                return DomainConstants.EmployeePermissions.UnassignedReason;

            if (employeeInactive)
                return DomainConstants.EmployeePermissions.EmployeeInactiveReason;

            if (roleUnavailable)
                return DomainConstants.EmployeePermissions.RoleUnavailableReason;

            if (roleInactive && grantedByRole)
                return string.Format(DomainConstants.EmployeePermissions.ConfiguredRoleInactive, roleName);

            if (roleInactive)
                return string.Format(DomainConstants.EmployeePermissions.NotGrantedByRole, roleName);

            if (grantedByRole && missingPrerequisites.Count == 1)
                return string.Format(DomainConstants.EmployeePermissions.MissingPrerequisiteReason, missingPrerequisites[0]);

            if (grantedByRole && missingPrerequisites.Count > 1)
            {
                var leadingNames = missingPrerequisites.Take(missingPrerequisites.Count - 1);
                var names = string.Join(", ", leadingNames) + " and " + missingPrerequisites[missingPrerequisites.Count - 1];
                return string.Format(DomainConstants.EmployeePermissions.MissingPrerequisitesReason, names);
            }

            return string.Format(DomainConstants.EmployeePermissions.NotGrantedByRole, roleName);
        }
        #endregion
    }
}
