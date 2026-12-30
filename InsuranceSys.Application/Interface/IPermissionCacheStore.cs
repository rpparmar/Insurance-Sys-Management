using InsuranceSys.Application.PermissionCache;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Provider-independent permission snapshot store. Implementations must not capture tenant resolvers or request state.
/// </summary>
public interface IPermissionCacheStore
{
    #region Contract
    /// <summary>
    /// Reads one snapshot. A miss, disabled provider, or fault never returns a grant payload.
    /// </summary>
    Task<PermissionCacheLookupResult<TSnapshot>> GetAsync<TSnapshot>(
        string key,
        CancellationToken cancellationToken = default)
        where TSnapshot : class;

    /// <summary>
    /// Publishes one snapshot under the supplied key. Faults are not stored.
    /// </summary>
    Task SetAsync<TSnapshot>(
        string key,
        TSnapshot snapshot,
        CancellationToken cancellationToken = default)
        where TSnapshot : class;

    /// <summary>
    /// Removes one snapshot. Missing keys are ignored.
    /// </summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    #endregion
}
