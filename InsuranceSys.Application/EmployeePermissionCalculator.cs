using System.Collections.Frozen;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application
{
    /// <summary>
    /// Pure employee permission calculation. Persistence and display formatting stay outside this type.
    /// </summary>
    public static class EmployeePermissionCalculator
    {
        #region Public Methods
        /// <summary>
        /// Calculates effective permissions from eligibility, recognized role grants, overrides, and catalogue dependencies.
        /// Prerequisites are never added silently.
        /// </summary>
        public static EmployeeEffectivePermissions Calculate(
            AssignableEmployeeDto employee,
            AgencyUserRoleDto? assignment,
            IReadOnlyList<string> storedGrants,
            IReadOnlyList<EmployeePermissionOverrideDto> storedOverrides)
        {
            var warnings = new List<string>();
            var recognizedGrants = RecognizeCodes(storedGrants, warnings, DomainConstants.EmployeePermissions.ObsoletePermissionWarning);
            var (allows, denies, obsoleteOverrides) = RecognizeOverrides(storedOverrides, warnings);
            var configured = recognizedGrants.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

            var unassigned = assignment == null;
            var roleUnavailable = assignment != null && (assignment.RoleIsMissing || assignment.RoleIsDeleted);
            var roleInactive = assignment != null && !roleUnavailable && !assignment.RoleIsActive;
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

            var provisional = BuildProvisionalGrants(recognizedGrants, allows, denies);
            var effectiveSet = eligibilityFailed
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : RetainSatisfiedPermissions(provisional);

            var details = new List<EmployeePermissionDetail>(PermissionCatalog.AllPermissions.Count);
            var hasMissingDependencies = false;
            var hasMissingAllowPrerequisites = false;
            var roleName = ResolveRoleDisplayName(assignment, unassigned, roleUnavailable);

            foreach (var permission in PermissionCatalog.AllPermissions)
            {
                var grantedByRole = configured.Contains(permission.Code);
                var overrideState = ResolveOverrideState(permission.Code, allows, denies);
                var provisionallyGranted = provisional.Contains(permission.Code);
                var missingPrerequisites = provisionallyGranted
                    ? FindMissingPrerequisites(permission.Code, provisional)
                    : [];

                if (missingPrerequisites.Count > 0)
                {
                    hasMissingDependencies = true;
                    if (overrideState == EmployeePermissionOverrideState.Allow)
                        hasMissingAllowPrerequisites = true;
                }

                var isEffective = !eligibilityFailed && provisionallyGranted && missingPrerequisites.Count == 0;
                var source = ResolveSource(
                    overrideState,
                    grantedByRole,
                    isEffective,
                    missingPrerequisites.Count > 0,
                    employeeInactive,
                    unassigned,
                    roleInactive,
                    roleUnavailable);

                details.Add(new EmployeePermissionDetail
                {
                    PermissionCode = permission.Code,
                    IsGrantedByRole = grantedByRole,
                    OverrideState = overrideState,
                    IsEffective = isEffective,
                    Availability = ResolveAvailability(provisionallyGranted, isEffective),
                    Source = source,
                    PermissionSource = FormatSource(source),
                    Explanation = BuildExplanation(
                        overrideState,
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
            if (hasMissingAllowPrerequisites)
                warnings.Add(DomainConstants.EmployeePermissionOverrides.MissingAllowPrerequisiteWarning);

            return new EmployeeEffectivePermissions
            {
                UserId = employee.UserId,
                EmployeeDisplayName = employee.DisplayName,
                Username = employee.Username,
                EmployeeIsActive = employee.IsActive,
                AssignedRoleId = assignment?.RoleId,
                AssignedRoleName = roleName,
                AssignedRoleIsActive = assignment != null && !roleUnavailable && assignment.RoleIsActive,
                HasManageableRole = assignment != null && !roleUnavailable && assignment.RoleId > 0,
                ResolutionStatus = ResolveStatus(
                    employeeInactive,
                    unassigned,
                    roleInactive,
                    roleUnavailable,
                    hasMissingDependencies
                        || warnings.Contains(DomainConstants.EmployeePermissions.ObsoletePermissionWarning)
                        || warnings.Contains(DomainConstants.EmployeePermissionOverrides.ObsoleteOverrideWarning)),
                ConfiguredRolePermissions = configured,
                ExplicitAllowPermissions = allows.ToFrozenSet(StringComparer.OrdinalIgnoreCase),
                ExplicitDenyPermissions = denies.ToFrozenSet(StringComparer.OrdinalIgnoreCase),
                EffectivePermissions = effectiveSet.ToFrozenSet(StringComparer.OrdinalIgnoreCase),
                ObsoleteOverrideCodes = obsoleteOverrides,
                PermissionDetails = details,
                ResolutionWarnings = warnings
            };
        }

        /// <summary>
        /// Returns missing prerequisite display names for explicit Allows in a proposed override set.
        /// </summary>
        public static IReadOnlyList<string> FindUnresolvedAllowDependencies(
            IReadOnlySet<string> roleGrants,
            IReadOnlyDictionary<string, bool> intendedOverrides)
        {
            var allows = intendedOverrides.Where(pair => pair.Value).Select(pair => pair.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var denies = intendedOverrides.Where(pair => !pair.Value).Select(pair => pair.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var provisional = BuildProvisionalGrants(roleGrants, allows, denies);
            var messages = new List<string>();

            foreach (var code in allows)
            {
                if (!PermissionCatalog.TryGetPermission(code, out var definition))
                    continue;

                foreach (var required in PermissionDependencyResolver.GetTransitivePrerequisites(code))
                {
                    if (provisional.Contains(required))
                        continue;

                    var requiredName = PermissionCatalog.TryGetPermission(required, out var requiredDefinition)
                        ? requiredDefinition.DisplayName
                        : required;
                    messages.Add(string.Format(
                        DomainConstants.EmployeePermissionOverrides.MissingDependencyItem,
                        definition.DisplayName,
                        requiredName));
                }
            }

            return messages;
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Builds provisional grants as (role grants UNION explicit allows) EXCEPT explicit denies.
        /// </summary>
        private static HashSet<string> BuildProvisionalGrants(
            IReadOnlySet<string> roleGrants,
            IReadOnlySet<string> allows,
            IReadOnlySet<string> denies)
        {
            var provisional = new HashSet<string>(roleGrants, StringComparer.OrdinalIgnoreCase);
            foreach (var code in allows)
                provisional.Add(code);
            foreach (var code in denies)
                provisional.Remove(code);
            return provisional;
        }

        /// <summary>
        /// Keeps only permissions whose mandatory prerequisites are also provisionally granted.
        /// </summary>
        private static HashSet<string> RetainSatisfiedPermissions(HashSet<string> provisional)
        {
            var effective = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var code in provisional)
            {
                if (FindMissingPrerequisites(code, provisional).Count == 0)
                    effective.Add(code);
            }

            return effective;
        }

        private static HashSet<string> RecognizeCodes(IReadOnlyList<string> storedCodes, List<string> warnings, string obsoleteWarning)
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
                warnings.Add(obsoleteWarning);

            return recognized;
        }

        private static (HashSet<string> Allows, HashSet<string> Denies, IReadOnlyList<string> Obsolete) RecognizeOverrides(
            IReadOnlyList<EmployeePermissionOverrideDto> storedOverrides,
            List<string> warnings)
        {
            var allows = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var denies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var obsolete = new List<string>();

            foreach (var item in storedOverrides)
            {
                if (PermissionCatalog.TryGetPermission(item.PermissionCode, out var definition))
                {
                    if (item.State == EmployeePermissionOverrideState.Allow)
                        allows.Add(definition.Code);
                    else if (item.State == EmployeePermissionOverrideState.Deny)
                        denies.Add(definition.Code);
                }
                else if (!string.IsNullOrWhiteSpace(item.PermissionCode))
                {
                    obsolete.Add(item.PermissionCode);
                }
            }

            if (obsolete.Count > 0)
                warnings.Add(DomainConstants.EmployeePermissionOverrides.ObsoleteOverrideWarning);

            return (allows, denies, obsolete);
        }

        private static EmployeePermissionOverrideState ResolveOverrideState(
            string permissionCode,
            HashSet<string> allows,
            HashSet<string> denies)
        {
            if (allows.Contains(permissionCode))
                return EmployeePermissionOverrideState.Allow;
            if (denies.Contains(permissionCode))
                return EmployeePermissionOverrideState.Deny;
            return EmployeePermissionOverrideState.Inherit;
        }

        private static IReadOnlyList<string> FindMissingPrerequisites(string permissionCode, IReadOnlySet<string> granted)
        {
            var missing = new List<string>();
            foreach (var required in PermissionDependencyResolver.GetTransitivePrerequisites(permissionCode))
            {
                if (granted.Contains(required))
                    continue;

                missing.Add(PermissionCatalog.TryGetPermission(required, out var definition)
                    ? definition.DisplayName
                    : required);
            }

            return missing;
        }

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

        private static EmployeePermissionAvailability ResolveAvailability(bool provisionallyGranted, bool isEffective)
        {
            if (isEffective)
                return EmployeePermissionAvailability.Granted;
            if (provisionallyGranted)
                return EmployeePermissionAvailability.Unavailable;
            return EmployeePermissionAvailability.NotGranted;
        }

        private static EmployeePermissionSource ResolveSource(
            EmployeePermissionOverrideState overrideState,
            bool grantedByRole,
            bool isEffective,
            bool missingPrerequisites,
            bool employeeInactive,
            bool unassigned,
            bool roleInactive,
            bool roleUnavailable)
        {
            if (unassigned)
                return EmployeePermissionSource.Unassigned;
            if (employeeInactive)
                return EmployeePermissionSource.EmployeeInactive;
            if (roleUnavailable)
                return EmployeePermissionSource.RoleUnavailable;
            if (roleInactive)
                return EmployeePermissionSource.RoleInactive;
            if (overrideState == EmployeePermissionOverrideState.Deny)
                return EmployeePermissionSource.ExplicitDeny;
            if (missingPrerequisites)
                return EmployeePermissionSource.MissingPrerequisite;
            if (overrideState == EmployeePermissionOverrideState.Allow)
                return EmployeePermissionSource.ExplicitAllow;
            if (grantedByRole && isEffective)
                return EmployeePermissionSource.InheritedAllow;
            return EmployeePermissionSource.InheritedNotGranted;
        }

        private static string FormatSource(EmployeePermissionSource source) => source switch
        {
            EmployeePermissionSource.InheritedAllow => DomainConstants.EmployeePermissionOverrides.InheritedAllow,
            EmployeePermissionSource.ExplicitAllow => DomainConstants.EmployeePermissionOverrides.ExplicitAllow,
            EmployeePermissionSource.ExplicitDeny => DomainConstants.EmployeePermissionOverrides.ExplicitDeny,
            EmployeePermissionSource.MissingPrerequisite => DomainConstants.EmployeePermissions.MissingPrerequisiteReason,
            EmployeePermissionSource.EmployeeInactive => DomainConstants.EmployeePermissions.EmployeeInactiveReason,
            EmployeePermissionSource.RoleInactive => DomainConstants.EmployeePermissions.InactiveRoleWarning,
            EmployeePermissionSource.Unassigned => DomainConstants.EmployeePermissions.UnassignedReason,
            EmployeePermissionSource.RoleUnavailable => DomainConstants.EmployeePermissions.RoleUnavailableReason,
            _ => DomainConstants.EmployeePermissionOverrides.InheritedNotGranted
        };

        private static string ResolveRoleDisplayName(
            AgencyUserRoleDto? assignment,
            bool unassigned,
            bool roleUnavailable)
        {
            if (unassigned)
                return DomainConstants.AgencyUserRoles.UnassignedLabel;
            if (roleUnavailable)
                return DomainConstants.AgencyUserRoles.UnavailableLabel;
            return string.IsNullOrWhiteSpace(assignment?.RoleName)
                ? DomainConstants.AgencyUserRoles.UnknownRoleSnapshot
                : assignment.RoleName;
        }

        private static string BuildExplanation(
            EmployeePermissionOverrideState overrideState,
            bool grantedByRole,
            bool isEffective,
            string roleName,
            bool employeeInactive,
            bool unassigned,
            bool roleInactive,
            bool roleUnavailable,
            IReadOnlyList<string> missingPrerequisites)
        {
            if (unassigned)
                return DomainConstants.EmployeePermissions.UnassignedReason;
            if (employeeInactive)
                return DomainConstants.EmployeePermissions.EmployeeInactiveReason;
            if (roleUnavailable)
                return DomainConstants.EmployeePermissions.RoleUnavailableReason;
            if (roleInactive && (grantedByRole || overrideState != EmployeePermissionOverrideState.Inherit))
                return string.Format(DomainConstants.EmployeePermissions.ConfiguredRoleInactive, roleName);
            if (roleInactive)
                return string.Format(DomainConstants.EmployeePermissions.NotGrantedByRole, roleName);

            if (overrideState == EmployeePermissionOverrideState.Deny)
                return DomainConstants.EmployeePermissionOverrides.ExplicitDeny;

            if (missingPrerequisites.Count == 1)
                return string.Format(DomainConstants.EmployeePermissions.MissingPrerequisiteReason, missingPrerequisites[0]);

            if (missingPrerequisites.Count > 1)
            {
                var leadingNames = missingPrerequisites.Take(missingPrerequisites.Count - 1);
                var names = string.Join(", ", leadingNames) + " and " + missingPrerequisites[missingPrerequisites.Count - 1];
                return string.Format(DomainConstants.EmployeePermissions.MissingPrerequisitesReason, names);
            }

            if (isEffective && overrideState == EmployeePermissionOverrideState.Allow)
                return DomainConstants.EmployeePermissionOverrides.ExplicitAllow;

            if (isEffective)
                return string.Format(DomainConstants.EmployeePermissions.GrantedThroughRole, roleName);

            return string.Format(DomainConstants.EmployeePermissions.NotGrantedByRole, roleName);
        }
        #endregion
    }
}
