using System.Collections.Concurrent;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.Interface;
using InsuranceSys.Application.PermissionCache;
using Microsoft.Extensions.Caching.Memory;

namespace InsuranceSys.Infrastructure.Caching
{
    /// <summary>
    /// Dedicated bounded memory store for permission snapshots. It does not use the shared application IMemoryCache.
    /// </summary>
    public sealed class MemoryPermissionCacheStore : IPermissionCacheStore, IDisposable
    {
        private readonly MemoryCache _cache;
        private readonly MemoryCacheEntryOptions _entryOptions;
        private readonly ConcurrentDictionary<string, Lazy<Task<object?>>> _inflight = new(StringComparer.Ordinal);
        private long _hits;
        private long _misses;
        private long _sets;
        private bool _disposed;

        /// <summary>
        /// Creates a dedicated cache with a finite entry capacity and absolute expiry.
        /// </summary>
        public MemoryPermissionCacheStore(PermissionCacheOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var capacity = options.Capacity > 0 ? options.Capacity : PermissionCacheConstants.DefaultCapacity;
            var expirationMinutes = options.AbsoluteExpirationMinutes > 0
                ? options.AbsoluteExpirationMinutes
                : PermissionCacheConstants.DefaultAbsoluteExpirationMinutes;

            _cache = new MemoryCache(new MemoryCacheOptions
            {
                SizeLimit = capacity
            });
            _entryOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(expirationMinutes),
                Size = 1,
                Priority = CacheItemPriority.Normal
            };
        }

        /// <summary>Low-cardinality hit count. Employee and permission lists are not recorded.</summary>
        public long HitCount => Interlocked.Read(ref _hits);

        /// <summary>Low-cardinality miss count, including evictions.</summary>
        public long MissCount => Interlocked.Read(ref _misses);

        /// <summary>Low-cardinality publish count.</summary>
        public long SetCount => Interlocked.Read(ref _sets);

        #region Public Methods
        /// <inheritdoc />
        public Task<PermissionCacheLookupResult<TSnapshot>> GetAsync<TSnapshot>(
            string key,
            CancellationToken cancellationToken = default)
            where TSnapshot : class
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(key))
                return Task.FromResult(PermissionCacheLookupResult<TSnapshot>.Miss());

            try
            {
                if (_cache.TryGetValue(key, out var stored) && stored is TSnapshot snapshot)
                {
                    Interlocked.Increment(ref _hits);
                    return Task.FromResult(PermissionCacheLookupResult<TSnapshot>.Hit(snapshot));
                }

                if (stored != null)
                    return Task.FromResult(PermissionCacheLookupResult<TSnapshot>.InvalidPayload());

                Interlocked.Increment(ref _misses);
                return Task.FromResult(PermissionCacheLookupResult<TSnapshot>.Miss());
            }
            catch (Exception)
            {
                return Task.FromResult(PermissionCacheLookupResult<TSnapshot>.Unavailable());
            }
        }

        /// <inheritdoc />
        public Task SetAsync<TSnapshot>(
            string key,
            TSnapshot snapshot,
            CancellationToken cancellationToken = default)
            where TSnapshot : class
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(key) || snapshot == null)
                return Task.CompletedTask;

            try
            {
                _cache.Set(key, snapshot, _entryOptions);
                Interlocked.Increment(ref _sets);
            }
            catch (Exception)
            {
                // A cache write failure must not change authorization. The next read falls back to the database.
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();

            if (!string.IsNullOrWhiteSpace(key))
                _cache.Remove(key);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Coalesces one miss load for a key. Failed or cancelled loads are not stored.
        /// </summary>
        public async Task<TSnapshot?> GetOrLoadAsync<TSnapshot>(
            string key,
            Func<CancellationToken, Task<TSnapshot?>> loader,
            CancellationToken cancellationToken = default)
            where TSnapshot : class
        {
            ArgumentNullException.ThrowIfNull(loader);
            cancellationToken.ThrowIfCancellationRequested();

            var existing = await GetAsync<TSnapshot>(key, cancellationToken).ConfigureAwait(false);
            if (existing.Status == PermissionCacheLookupStatus.Hit)
                return existing.Snapshot;

            var lazy = _inflight.GetOrAdd(
                key,
                _ => new Lazy<Task<object?>>(
                    () => LoadAndPublishAsync(key, loader, cancellationToken),
                    LazyThreadSafetyMode.ExecutionAndPublication));

            try
            {
                var loaded = await lazy.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
                return loaded as TSnapshot;
            }
            finally
            {
                _inflight.TryRemove(key, out _);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _cache.Dispose();
        }
        #endregion

        #region Private Helpers
        private async Task<object?> LoadAndPublishAsync<TSnapshot>(
            string key,
            Func<CancellationToken, Task<TSnapshot?>> loader,
            CancellationToken cancellationToken)
            where TSnapshot : class
        {
            try
            {
                var loaded = await loader(cancellationToken).ConfigureAwait(false);
                if (loaded != null)
                    await SetAsync(key, loaded, cancellationToken).ConfigureAwait(false);

                return loaded;
            }
            catch
            {
                _inflight.TryRemove(key, out _);
                throw;
            }
        }
        #endregion
    }
}
