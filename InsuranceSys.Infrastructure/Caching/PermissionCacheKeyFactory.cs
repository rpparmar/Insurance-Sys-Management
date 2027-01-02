using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.PermissionCache;
using InsuranceSys.Domain.Permissions;
using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Infrastructure.Caching
{
    /// <summary>
    /// Builds collision-safe permission cache keys from trusted identity and authoritative versions.
    /// </summary>
    public static class PermissionCacheKeyFactory
    {
        private const char Separator = '|';

        /// <summary>
        /// Builds the assignment snapshot key for one agency employee and assignment generation.
        /// </summary>
        public static string CreateAssignmentKey(
            PermissionCacheOptions options,
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision,
            string tenantRoutingIdentity)
        {
            return CreateKey(
                options,
                agencyId,
                PermissionCacheSnapshotKind.Assignment,
                employeeUserId,
                assignmentRowVersion,
                roleRowVersion: null,
                overrideRevision,
                tenantRoutingIdentity);
        }

        /// <summary>
        /// Builds the shared role-grant key for one agency role version.
        /// </summary>
        public static string CreateRoleGrantKey(
            PermissionCacheOptions options,
            int agencyId,
            int roleId,
            byte[] roleRowVersion,
            string tenantRoutingIdentity)
        {
            return CreateKey(
                options,
                agencyId,
                PermissionCacheSnapshotKind.RoleGrants,
                roleId,
                assignmentRowVersion: null,
                roleRowVersion,
                overrideRevision: null,
                tenantRoutingIdentity);
        }

        /// <summary>
        /// Builds the employee override key for one assignment generation and collection revision.
        /// </summary>
        public static string CreateOverrideKey(
            PermissionCacheOptions options,
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision,
            string tenantRoutingIdentity)
        {
            return CreateKey(
                options,
                agencyId,
                PermissionCacheSnapshotKind.EmployeeOverrides,
                employeeUserId,
                assignmentRowVersion,
                roleRowVersion: null,
                overrideRevision,
                tenantRoutingIdentity);
        }

        /// <summary>
        /// Encodes opaque RowVersion bytes as uppercase hex so distinct tokens cannot collide.
        /// </summary>
        public static string EncodeRowVersion(byte[]? rowVersion)
        {
            if (rowVersion == null || rowVersion.Length == 0)
                return string.Empty;

            return Convert.ToHexString(rowVersion);
        }

        /// <summary>
        /// True when the token is a SQL Server rowversion value.
        /// </summary>
        public static bool IsValidRowVersion(byte[]? rowVersion) =>
            rowVersion is { Length: DomainConstants.PermissionCache.RowVersionLength };

        private static string CreateKey(
            PermissionCacheOptions options,
            int agencyId,
            PermissionCacheSnapshotKind kind,
            int subjectId,
            byte[]? assignmentRowVersion,
            byte[]? roleRowVersion,
            long? overrideRevision,
            string tenantRoutingIdentity)
        {
            ArgumentNullException.ThrowIfNull(options);

            var environmentName = Encode(options.EnvironmentName);
            var tenantGeneration = Encode(string.IsNullOrWhiteSpace(options.TenantGeneration)
                ? PermissionCacheConstants.DefaultTenantGeneration
                : options.TenantGeneration);
            var catalogVersion = Encode(PermissionCatalog.Version);
            var routingIdentity = Encode(tenantRoutingIdentity);

            return string.Join(
                Separator,
                environmentName,
                PermissionCacheConstants.ApplicationNamespace,
                PermissionCacheConstants.FormatVersion.ToString(),
                catalogVersion,
                agencyId.ToString(),
                agencyId.ToString(),
                tenantGeneration,
                routingIdentity,
                kind.ToString(),
                subjectId.ToString(),
                EncodeRowVersion(assignmentRowVersion),
                EncodeRowVersion(roleRowVersion),
                overrideRevision?.ToString() ?? string.Empty);
        }

        private static string Encode(string? value) =>
            Uri.EscapeDataString(value?.Trim() ?? string.Empty);
    }
}
