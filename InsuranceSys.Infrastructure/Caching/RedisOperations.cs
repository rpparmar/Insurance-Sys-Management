using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using static InsuranceSys.Infrastructure.Caching.RedisConstants;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>Bounds optional cache failures without catching errors from authoritative work.</summary>
internal sealed class RedisOperations(
    RedisSettings settings,
    IDataProtectionProvider protection,
    ILogger<RedisOperations> logger,
    IDistributedCache sessionCache,
    RedisCache? permissionOnlyCache = null)
{
    #region Fields & Constants
    private long _retryAt;
    private long _logAt;
    private long _recoveryLogAt;
    #endregion

    #region Properties
    internal IDistributedCache Cache { get; } = permissionOnlyCache ?? sessionCache;
    internal RedisSettings Settings => settings;
    #endregion

    #region Public Methods
    internal async Task<T> TryAsync<T>(string operation, Func<Task<T>> action, T unavailable,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var retryAt = Volatile.Read(ref _retryAt);
        if (Environment.TickCount64 < retryAt)
            return unavailable;

        try
        {
            var result = await action().ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (retryAt != 0 && Interlocked.CompareExchange(ref _retryAt, 0, retryAt) == retryAt
                && CanLog(ref _recoveryLogAt))
                logger.LogInformation(Recovery);
            return result;
        }
        catch (Exception error) when (error is RedisException or TimeoutException or IOException
            or System.Net.Sockets.SocketException or System.Security.Authentication.AuthenticationException
            or CryptographicException or JsonException or InvalidOperationException or ArgumentException
            or NotSupportedException or FormatException or OverflowException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (error is RedisException or TimeoutException or IOException or System.Net.Sockets.SocketException)
                Interlocked.Exchange(ref _retryAt, Environment.TickCount64 + BackoffMilliseconds);
            if (CanLog(ref _logAt))
                logger.LogWarning(Failure, operation);
            return unavailable;
        }
    }

    internal async Task<T?> ReadAsync<T>(string key, CancellationToken cancellationToken) where T : class
    {
        var bytes = await Cache.GetAsync(key, cancellationToken).ConfigureAwait(false);
        if (bytes == null)
            return null;

        var clear = Protector<T>(key).Unprotect(bytes);
        return JsonSerializer.Deserialize<T>(clear) ?? throw new JsonException();
    }

    internal Task WriteAsync<T>(string key, T value, DateTimeOffset deadline, TimeSpan? sliding,
        CancellationToken cancellationToken) where T : class
    {
        var bytes = Protector<T>(key).Protect(JsonSerializer.SerializeToUtf8Bytes(value));
        return Cache.SetAsync(key, bytes, new DistributedCacheEntryOptions
        {
            AbsoluteExpiration = deadline,
            SlidingExpiration = sliding
        }, cancellationToken);
    }

    internal void Reject()
    {
        if (CanLog(ref _logAt))
            logger.LogWarning(Failure, Invalid);
    }
    #endregion

    #region Private Helpers
    private IDataProtector Protector<T>(string key) =>
        protection.CreateProtector(settings.Prefix, key, typeof(T).FullName ?? typeof(T).Name);

    private static bool CanLog(ref long next)
    {
        var now = Environment.TickCount64;
        var current = Volatile.Read(ref next);
        return now >= current && Interlocked.CompareExchange(ref next, now + LogIntervalMilliseconds, current) == current;
    }
    #endregion
}
