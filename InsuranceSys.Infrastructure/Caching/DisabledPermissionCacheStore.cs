using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PermissionCache;

namespace InsuranceSys.Infrastructure.Caching
{
    /// <summary>
    /// No-op permission cache store used when the provider is Disabled.
    /// </summary>
    public sealed class DisabledPermissionCacheStore : IPermissionCacheStore
    {
        #region Public Methods
        /// <inheritdoc />
        public Task<PermissionCacheLookupResult<TSnapshot>> GetAsync<TSnapshot>(
            string key,
            CancellationToken cancellationToken = default)
            where TSnapshot : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(PermissionCacheLookupResult<TSnapshot>.Disabled());
        }

        /// <inheritdoc />
        public Task SetAsync<TSnapshot>(
            string key,
            TSnapshot snapshot,
            CancellationToken cancellationToken = default)
            where TSnapshot : class
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
        #endregion
    }
}
