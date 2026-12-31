using System.Security.Cryptography;
using System.Text.Json;
using InsuranceSys.Application;
using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PermissionCache;
using static InsuranceSys.Infrastructure.Caching.RedisConstants;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>Stores protected snapshots under the coordinator's complete versioned key.</summary>
internal sealed class RedisPermissionCacheStore(RedisOperations redis, PermissionCacheOptions options) : IPermissionCacheStore
{
    private sealed record Entry<T>(DateTimeOffset Deadline, T Snapshot);

    #region Public Methods
    /// <inheritdoc />
    public Task<PermissionCacheLookupResult<T>> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(key) || !Supported<T>())
            return Task.FromResult(PermissionCacheLookupResult<T>.InvalidPayload());

        return redis.TryAsync(Read, async () =>
        {
            try
            {
                var entry = await redis.ReadAsync<Entry<T>>(Permissions + key, cancellationToken).ConfigureAwait(false);
                if (entry == null || entry.Deadline <= DateTimeOffset.UtcNow)
                    return PermissionCacheLookupResult<T>.Miss();
                if (entry.Snapshot != null)
                    return PermissionCacheLookupResult<T>.Hit(entry.Snapshot);
            }
            catch (Exception error) when (error is CryptographicException or JsonException)
            {
                redis.Reject();
            }
            return PermissionCacheLookupResult<T>.InvalidPayload();
        }, PermissionCacheLookupResult<T>.Unavailable(), cancellationToken);
    }

    /// <inheritdoc />
    public Task SetAsync<T>(string key, T snapshot, CancellationToken cancellationToken = default) where T : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(key) || snapshot == null || !Supported<T>())
            return Task.CompletedTask;

        return redis.TryAsync(Write, async () =>
        {
            var deadline = DateTimeOffset.UtcNow.AddMinutes(options.AbsoluteExpirationMinutes);
            await redis.WriteAsync(Permissions + key, new Entry<T>(deadline, snapshot), deadline, null, cancellationToken)
                .ConfigureAwait(false);
            return true;
        }, false, cancellationToken);
    }

    /// <inheritdoc />
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        redis.TryAsync(Eviction, async () =>
        {
            if (!string.IsNullOrWhiteSpace(key))
                await redis.Cache.RemoveAsync(Permissions + key, cancellationToken).ConfigureAwait(false);
            return true;
        }, false, cancellationToken);
    #endregion

    private static bool Supported<T>() => typeof(T) == typeof(EmployeeAssignmentSnapshot)
        || typeof(T) == typeof(RoleGrantSnapshot) || typeof(T) == typeof(EmployeeOverrideSnapshot);
}
