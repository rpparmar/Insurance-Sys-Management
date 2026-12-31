using System.Security.Cryptography;
using System.Text.Json;
using InsuranceSys.Application.Interface;
using StackExchange.Redis;
using static InsuranceSys.Infrastructure.Caching.RedisConstants;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>Atomic agency pointers select immutable, separately protected distributed entries.</summary>
internal sealed class RedisTenantConnectionCache(RedisOperations redis) : ITenantConnectionCache
{
    #region Fields & Constants
    internal readonly record struct Observation(string? Token, string? Connection);
    private sealed record Route(int Agency, DateTimeOffset Deadline, string Connection);
    private RedisSettings Settings => redis.Settings;
    #endregion

    #region Public Methods
    /// <inheritdoc />
    public async Task<string?> GetConnectionStringAsync(int tenantId) =>
        (await ObserveAsync(tenantId, CancellationToken.None).ConfigureAwait(false)).Connection;

    /// <summary>A caller without a pre-load token can refresh an identical entry but cannot introduce a route.</summary>
    public async Task SetConnectionStringAsync(int tenantId, string connectionString)
    {
        if (tenantId <= 0 || string.IsNullOrWhiteSpace(connectionString))
            return;

        // The distributed read already refreshes sliding expiry without extending the absolute deadline.
        var current = await ObserveAsync(tenantId, CancellationToken.None).ConfigureAwait(false);
        if (current.Connection != null && !string.Equals(current.Connection, connectionString, StringComparison.Ordinal))
            await RejectAsync(tenantId, current, CancellationToken.None).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task InvalidateAsync(int tenantId) => tenantId <= 0 ? Task.CompletedTask :
        redis.TryAsync(Eviction, async () =>
        {
            await redis.Cache.RemoveAsync(Pointer(tenantId)).ConfigureAwait(false);
            return true;
        }, false, CancellationToken.None);

    internal Task<Observation> ObserveAsync(int agency, CancellationToken cancellationToken)
    {
        if (agency <= 0)
            return Task.FromResult(default(Observation));

        return redis.TryAsync(Read, async () =>
        {
            var database = await DatabaseAsync(cancellationToken).ConfigureAwait(false);
            var token = (string?)await database.ScriptEvaluateAsync(Observe,
                [Settings.Prefix + Pointer(agency)], [NewToken(), (long)Settings.Absolute.TotalMilliseconds])
                .WaitAsync(cancellationToken).ConfigureAwait(false);
            if (!Guid.TryParseExact(token, TokenFormat, out _))
            {
                redis.Reject();
                if (token != null)
                    await ReplaceAsync(agency, token, string.Empty, cancellationToken).ConfigureAwait(false);
                return default;
            }

            try
            {
                var entry = await redis.ReadAsync<Route>(DataKey(agency, token), cancellationToken).ConfigureAwait(false);
                if (entry == null)
                    return new Observation(token, null);
                if (entry.Agency == agency && entry.Deadline > DateTimeOffset.UtcNow
                    && !string.IsNullOrWhiteSpace(entry.Connection))
                    return new Observation(token, entry.Connection);
            }
            catch (Exception error) when (error is CryptographicException or JsonException)
            {
                // Detach only the specific broken value observed by this reader.
                await RejectAsync(agency, new Observation(token, null), cancellationToken).ConfigureAwait(false);
                return default;
            }
            await RejectAsync(agency, new Observation(token, null), cancellationToken).ConfigureAwait(false);
            return default;
        }, default(Observation), cancellationToken);
    }

    internal Task PublishAsync(int agency, Observation observed, string connection, CancellationToken cancellationToken)
    {
        if (agency <= 0 || observed.Token == null || string.IsNullOrWhiteSpace(connection))
            return Task.CompletedTask;

        return redis.TryAsync(Write, async () =>
        {
            var next = NewToken();
            var deadline = DateTimeOffset.UtcNow + Settings.Absolute;
            await redis.WriteAsync(DataKey(agency, next), new Route(agency, deadline, connection),
                deadline, Settings.Sliding, cancellationToken).ConfigureAwait(false);
            // A losing candidate has a finite TTL and was never reachable through the pointer.
            await ReplaceAsync(agency, observed.Token, next, cancellationToken).ConfigureAwait(false);
            return true;
        }, false, cancellationToken);
    }

    internal Task RejectAsync(int agency, Observation observed, CancellationToken cancellationToken)
    {
        redis.Reject();
        return observed.Token == null ? Task.CompletedTask :
            redis.TryAsync(Eviction, async () =>
            {
                await ReplaceAsync(agency, observed.Token, string.Empty, cancellationToken).ConfigureAwait(false);
                return true;
            }, false, cancellationToken);
    }
    #endregion

    #region Private Helpers
    private async Task<IDatabase> DatabaseAsync(CancellationToken cancellationToken)
    {
        var connection = await Settings.ConnectAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        return connection.GetDatabase();
    }

    private async Task ReplaceAsync(int agency, string previous, string next, CancellationToken cancellationToken)
    {
        var database = await DatabaseAsync(cancellationToken).ConfigureAwait(false);
        await database.ScriptEvaluateAsync(Replace, [Settings.Prefix + Pointer(agency)],
            [previous, next, (long)Settings.Absolute.TotalMilliseconds]).WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string Pointer(int agency) => FormattableString.Invariant($"{Tenant}{agency}");
    private static string DataKey(int agency, string token) => $"{Pointer(agency)}:{token}";
    private static string NewToken() => Guid.NewGuid().ToString(TokenFormat);
    #endregion
}
