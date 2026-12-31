using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PermissionCache;
using InsuranceSys.Domain.Permissions;

namespace InsuranceSys.Infrastructure.Caching
{
    /// <summary>
    /// Validates permission cache keys and snapshots. Cross-request reuse requires an enabled store and a verified tenant binding.
    /// </summary>
    public sealed class PermissionCacheCoordinator : IPermissionCacheCoordinator
    {
        private readonly IPermissionCacheStore _store;
        private readonly PermissionCacheOptions _options;
        private readonly IPermissionCacheTenantBinding _tenantBinding;

        /// <summary>
        /// Creates the coordinator with the configured store, non-secret cache options, and request tenant binding.
        /// </summary>
        public PermissionCacheCoordinator(
            IPermissionCacheStore store,
            PermissionCacheOptions options,
            IPermissionCacheTenantBinding tenantBinding)
        {
            _store = store;
            _options = options;
            _tenantBinding = tenantBinding;
        }

        #region Public Methods
        /// <inheritdoc />
        public bool IsCrossRequestReuseEnabled =>
            PermissionCacheConstants.AllowCrossRequestReuse
            && _options.Enabled
            && (string.Equals(_options.Provider, PermissionCacheConstants.MemoryProvider, StringComparison.OrdinalIgnoreCase)
                || string.Equals(_options.Provider, PermissionCacheConstants.RedisProvider, StringComparison.OrdinalIgnoreCase))
            && !string.IsNullOrWhiteSpace(_tenantBinding.RoutingIdentity);

        /// <inheritdoc />
        public PermissionCacheEntryMetadata CreateMetadata(int agencyId, PermissionCacheSnapshotKind kind)
        {
            return new PermissionCacheEntryMetadata
            {
                EnvironmentName = _options.EnvironmentName,
                ApplicationNamespace = PermissionCacheConstants.ApplicationNamespace,
                FormatVersion = PermissionCacheConstants.FormatVersion,
                CatalogVersion = PermissionCatalog.Version,
                AgencyId = agencyId,
                TenantId = agencyId,
                TenantGeneration = string.IsNullOrWhiteSpace(_options.TenantGeneration)
                    ? PermissionCacheConstants.DefaultTenantGeneration
                    : _options.TenantGeneration,
                TenantRoutingIdentity = _tenantBinding.RoutingIdentity,
                Kind = kind
            };
        }

        /// <inheritdoc />
        public Task<PermissionCacheLookupResult<EmployeeAssignmentSnapshot>> GetAssignmentAsync(
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision,
            CancellationToken cancellationToken = default)
        {
            if (!CanUseStore(agencyId, employeeUserId) || !PermissionCacheKeyFactory.IsValidRowVersion(assignmentRowVersion))
                return Task.FromResult(DisabledOrMiss<EmployeeAssignmentSnapshot>(agencyId, employeeUserId));

            var key = PermissionCacheKeyFactory.CreateAssignmentKey(
                _options,
                agencyId,
                employeeUserId,
                assignmentRowVersion,
                overrideRevision,
                _tenantBinding.RoutingIdentity);
            return GetValidatedAsync<EmployeeAssignmentSnapshot>(
                key,
                snapshot => IsAssignmentValid(snapshot, agencyId, employeeUserId, assignmentRowVersion, overrideRevision),
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<PermissionCacheLookupResult<RoleGrantSnapshot>> GetRoleGrantsAsync(
            int agencyId,
            int roleId,
            byte[] roleRowVersion,
            CancellationToken cancellationToken = default)
        {
            if (!CanUseStore(agencyId, roleId) || !PermissionCacheKeyFactory.IsValidRowVersion(roleRowVersion))
                return Task.FromResult(DisabledOrMiss<RoleGrantSnapshot>(agencyId, roleId));

            var key = PermissionCacheKeyFactory.CreateRoleGrantKey(
                _options,
                agencyId,
                roleId,
                roleRowVersion,
                _tenantBinding.RoutingIdentity);
            return GetValidatedAsync<RoleGrantSnapshot>(
                key,
                snapshot => IsRoleGrantValid(snapshot, agencyId, roleId, roleRowVersion),
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<PermissionCacheLookupResult<EmployeeOverrideSnapshot>> GetOverridesAsync(
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision,
            CancellationToken cancellationToken = default)
        {
            if (!CanUseStore(agencyId, employeeUserId) || !PermissionCacheKeyFactory.IsValidRowVersion(assignmentRowVersion))
                return Task.FromResult(DisabledOrMiss<EmployeeOverrideSnapshot>(agencyId, employeeUserId));

            var key = PermissionCacheKeyFactory.CreateOverrideKey(
                _options,
                agencyId,
                employeeUserId,
                assignmentRowVersion,
                overrideRevision,
                _tenantBinding.RoutingIdentity);
            return GetValidatedAsync<EmployeeOverrideSnapshot>(
                key,
                snapshot => IsOverrideValid(snapshot, agencyId, employeeUserId, assignmentRowVersion, overrideRevision),
                cancellationToken);
        }

        /// <inheritdoc />
        public Task PublishAssignmentAsync(
            EmployeeAssignmentSnapshot snapshot,
            CancellationToken cancellationToken = default)
        {
            if (!IsCrossRequestReuseEnabled
                || snapshot?.Metadata == null
                || !PermissionCacheKeyFactory.IsValidRowVersion(ConvertHex(snapshot.AssignmentRowVersionHex)))
            {
                return Task.CompletedTask;
            }

            var key = PermissionCacheKeyFactory.CreateAssignmentKey(
                _options,
                snapshot.Metadata.AgencyId,
                snapshot.EmployeeUserId,
                ConvertHex(snapshot.AssignmentRowVersionHex)!,
                snapshot.OverrideRevision,
                _tenantBinding.RoutingIdentity);
            return _store.SetAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task PublishRoleGrantsAsync(
            RoleGrantSnapshot snapshot,
            CancellationToken cancellationToken = default)
        {
            if (!IsCrossRequestReuseEnabled
                || snapshot?.Metadata == null
                || snapshot.StoredGrantCodes.Count > PermissionCatalog.AllPermissions.Count * 2
                || !PermissionCacheKeyFactory.IsValidRowVersion(ConvertHex(snapshot.RoleRowVersionHex)))
            {
                return Task.CompletedTask;
            }

            var key = PermissionCacheKeyFactory.CreateRoleGrantKey(
                _options,
                snapshot.Metadata.AgencyId,
                snapshot.RoleId,
                ConvertHex(snapshot.RoleRowVersionHex)!,
                _tenantBinding.RoutingIdentity);
            return _store.SetAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task PublishOverridesAsync(
            EmployeeOverrideSnapshot snapshot,
            CancellationToken cancellationToken = default)
        {
            if (!IsCrossRequestReuseEnabled
                || snapshot?.Metadata == null
                || !snapshot.HasVerifiedAssignment
                || snapshot.AllowCodes.Count + snapshot.DenyCodes.Count > PermissionCatalog.AllPermissions.Count * 2
                || !PermissionCacheKeyFactory.IsValidRowVersion(ConvertHex(snapshot.AssignmentRowVersionHex)))
            {
                return Task.CompletedTask;
            }

            var key = PermissionCacheKeyFactory.CreateOverrideKey(
                _options,
                snapshot.Metadata.AgencyId,
                snapshot.EmployeeUserId,
                ConvertHex(snapshot.AssignmentRowVersionHex)!,
                snapshot.OverrideRevision,
                _tenantBinding.RoutingIdentity);
            return _store.SetAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task RemoveAssignmentAsync(
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision,
            CancellationToken cancellationToken = default)
        {
            if (!PermissionCacheKeyFactory.IsValidRowVersion(assignmentRowVersion)
                || string.IsNullOrWhiteSpace(_tenantBinding.RoutingIdentity))
            {
                return Task.CompletedTask;
            }

            var key = PermissionCacheKeyFactory.CreateAssignmentKey(
                _options,
                agencyId,
                employeeUserId,
                assignmentRowVersion,
                overrideRevision,
                _tenantBinding.RoutingIdentity);
            return _store.RemoveAsync(key, cancellationToken);
        }

        /// <inheritdoc />
        public Task RemoveRoleGrantsAsync(
            int agencyId,
            int roleId,
            byte[] roleRowVersion,
            CancellationToken cancellationToken = default)
        {
            if (!PermissionCacheKeyFactory.IsValidRowVersion(roleRowVersion)
                || string.IsNullOrWhiteSpace(_tenantBinding.RoutingIdentity))
            {
                return Task.CompletedTask;
            }

            var key = PermissionCacheKeyFactory.CreateRoleGrantKey(
                _options,
                agencyId,
                roleId,
                roleRowVersion,
                _tenantBinding.RoutingIdentity);
            return _store.RemoveAsync(key, cancellationToken);
        }

        /// <inheritdoc />
        public Task RemoveOverridesAsync(
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision,
            CancellationToken cancellationToken = default)
        {
            if (!PermissionCacheKeyFactory.IsValidRowVersion(assignmentRowVersion)
                || string.IsNullOrWhiteSpace(_tenantBinding.RoutingIdentity))
            {
                return Task.CompletedTask;
            }

            var key = PermissionCacheKeyFactory.CreateOverrideKey(
                _options,
                agencyId,
                employeeUserId,
                assignmentRowVersion,
                overrideRevision,
                _tenantBinding.RoutingIdentity);
            return _store.RemoveAsync(key, cancellationToken);
        }
        #endregion

        #region Private Helpers
        private bool CanUseStore(int agencyId, int subjectId) =>
            IsCrossRequestReuseEnabled && agencyId > 0 && subjectId > 0;

        private PermissionCacheLookupResult<TSnapshot> DisabledOrMiss<TSnapshot>(int agencyId, int subjectId)
            where TSnapshot : class
        {
            if (!IsCrossRequestReuseEnabled)
                return PermissionCacheLookupResult<TSnapshot>.Disabled();

            return agencyId > 0 && subjectId > 0
                ? PermissionCacheLookupResult<TSnapshot>.Miss()
                : PermissionCacheLookupResult<TSnapshot>.InvalidPayload();
        }

        private async Task<PermissionCacheLookupResult<TSnapshot>> GetValidatedAsync<TSnapshot>(
            string key,
            Func<TSnapshot, bool> isValid,
            CancellationToken cancellationToken)
            where TSnapshot : class
        {
            cancellationToken.ThrowIfCancellationRequested();

            PermissionCacheLookupResult<TSnapshot> lookup;
            try
            {
                lookup = await _store.GetAsync<TSnapshot>(key, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                return PermissionCacheLookupResult<TSnapshot>.Unavailable();
            }

            if (lookup.Status != PermissionCacheLookupStatus.Hit || lookup.Snapshot == null)
                return lookup;

            if (isValid(lookup.Snapshot))
                return lookup;

            await _store.RemoveAsync(key, cancellationToken).ConfigureAwait(false);
            return PermissionCacheLookupResult<TSnapshot>.InvalidPayload();
        }

        private bool IsAssignmentValid(
            EmployeeAssignmentSnapshot snapshot,
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision)
        {
            return IsMetadataValid(snapshot.Metadata, agencyId, PermissionCacheSnapshotKind.Assignment)
                && snapshot.EmployeeUserId == employeeUserId
                && snapshot.OverrideRevision == overrideRevision
                && string.Equals(
                    snapshot.AssignmentRowVersionHex,
                    PermissionCacheKeyFactory.EncodeRowVersion(assignmentRowVersion),
                    StringComparison.Ordinal);
        }

        private bool IsRoleGrantValid(
            RoleGrantSnapshot snapshot,
            int agencyId,
            int roleId,
            byte[] roleRowVersion)
        {
            return IsMetadataValid(snapshot.Metadata, agencyId, PermissionCacheSnapshotKind.RoleGrants)
                && snapshot.RoleId == roleId
                && snapshot.StoredGrantCodes.Count <= PermissionCatalog.AllPermissions.Count * 2
                && string.Equals(
                    snapshot.RoleRowVersionHex,
                    PermissionCacheKeyFactory.EncodeRowVersion(roleRowVersion),
                    StringComparison.Ordinal);
        }

        private bool IsOverrideValid(
            EmployeeOverrideSnapshot snapshot,
            int agencyId,
            int employeeUserId,
            byte[] assignmentRowVersion,
            long overrideRevision)
        {
            return snapshot.HasVerifiedAssignment
                && IsMetadataValid(snapshot.Metadata, agencyId, PermissionCacheSnapshotKind.EmployeeOverrides)
                && snapshot.EmployeeUserId == employeeUserId
                && snapshot.OverrideRevision == overrideRevision
                && snapshot.AllowCodes.Count + snapshot.DenyCodes.Count <= PermissionCatalog.AllPermissions.Count * 2
                && string.Equals(
                    snapshot.AssignmentRowVersionHex,
                    PermissionCacheKeyFactory.EncodeRowVersion(assignmentRowVersion),
                    StringComparison.Ordinal);
        }

        private bool IsMetadataValid(
            PermissionCacheEntryMetadata? metadata,
            int agencyId,
            PermissionCacheSnapshotKind kind)
        {
            if (metadata == null)
                return false;

            return metadata.Kind == kind
                && metadata.AgencyId == agencyId
                && metadata.TenantId == agencyId
                && metadata.FormatVersion == PermissionCacheConstants.FormatVersion
                && string.Equals(metadata.CatalogVersion, PermissionCatalog.Version, StringComparison.Ordinal)
                && string.Equals(metadata.ApplicationNamespace, PermissionCacheConstants.ApplicationNamespace, StringComparison.Ordinal)
                && string.Equals(metadata.EnvironmentName, _options.EnvironmentName, StringComparison.Ordinal)
                && string.Equals(metadata.TenantRoutingIdentity, _tenantBinding.RoutingIdentity, StringComparison.Ordinal)
                && string.Equals(
                    metadata.TenantGeneration,
                    string.IsNullOrWhiteSpace(_options.TenantGeneration)
                        ? PermissionCacheConstants.DefaultTenantGeneration
                        : _options.TenantGeneration,
                    StringComparison.Ordinal);
        }

        private static byte[]? ConvertHex(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex) || hex.Length != ConstantsRowVersionHexLength)
                return null;

            try
            {
                return Convert.FromHexString(hex);
            }
            catch (FormatException)
            {
                return null;
            }
        }

        private const int ConstantsRowVersionHexLength = InsuranceSys.Domain.Constants.PermissionCache.RowVersionLength * 2;
        #endregion
    }
}
