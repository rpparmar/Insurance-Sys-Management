namespace InsuranceSys.Infrastructure.Caching;

/// <summary>Deployment defaults, versioned key segments and sanitized diagnostics.</summary>
internal static class RedisConstants
{
    #region Fields & Constants
    internal const string RingSetting = "DataProtection:SharedKeyRingPath";
    internal const string AppSetting = "DataProtection:ApplicationName";
    internal const string InvalidRing = "Specify an absolute shared key directory outside the application and a common Data Protection application name.";
    internal const string Section = "Caching";
    internal const string Redis = "Redis";
    internal const string Instance = "InsureSysManagement:";
    internal const string Generation = "1";
    internal const int ConnectTimeout = 5000;
    internal const int OperationTimeout = 3000;
    internal const int Retries = 2;
    internal const int MaxTimeout = 60000;
    internal const int MaxRetries = 5;
    internal const int MaxMinutes = 525600;
    internal const int SlidingMinutes = 15;
    internal const int AbsoluteMinutes = 60;
    internal const string SlidingSetting = "TenantCache:SlidingExpirationMinutes";
    internal const string AbsoluteSetting = "TenantCache:AbsoluteExpirationMinutes";
    internal const string Identifier = @"\A[a-zA-Z0-9_.-]{1,96}\z";
    internal const string PrefixPattern = @"\A[a-zA-Z0-9_.-]{1,96}:\z";
    internal const string Version = "InsureSys:v1:";
    internal const string Tenant = "tenant:";
    internal const string Permissions = "permissions:";
    internal const string InvalidProvider = "Caching provider must be Memory or Redis.";
    internal const string InvalidConfiguration = "Invalid Redis connection, namespace, generation, timeout, retry or expiration settings.";
    internal const string Startup = "Tenant/session cache {Provider}, permission store {PermissionProvider}, reuse configured {Enabled} subject to verified routing";
    internal const string Failure = "Protected cache operation failed ({Operation}). Verify Redis availability and shared key configuration.";
    internal const string Recovery = "Redis cache operations resumed.";
    internal const string Read = "read";
    internal const string Write = "write";
    internal const string Eviction = "invalidation";
    internal const string Invalid = "invalid payload or routing mismatch";
    internal const string RoutingUnavailable = "Active tenant routing is unavailable.";
    internal const int BackoffMilliseconds = 5000;
    internal const int LogIntervalMilliseconds = 60000;
    internal const string TokenFormat = "N";
    internal const string Observe = """
        local current = redis.call('GET', KEYS[1])
        if current then return current end
        redis.call('PSETEX', KEYS[1], ARGV[2], ARGV[1])
        return ARGV[1]
        """;
    internal const string Replace = """
        if redis.call('GET', KEYS[1]) ~= ARGV[1] then return 0 end
        if ARGV[2] == '' then return redis.call('DEL', KEYS[1]) end
        redis.call('PSETEX', KEYS[1], ARGV[3], ARGV[2])
        return 1
        """;
    #endregion
}
