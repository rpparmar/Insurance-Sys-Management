using Microsoft.AspNetCore.DataProtection;
using System.Text.RegularExpressions;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using static InsuranceSys.Infrastructure.Caching.RedisConstants;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>Selects cache implementations once, before session services are registered.</summary>
public static class CacheRegistration
{
    private static readonly TimeSpan SettingsRegexTimeout = TimeSpan.FromMilliseconds(100);

    /// <summary>Provider selection message for the SQL startup log.</summary>
    public const string StartupMessage = Startup;

    /// <summary>Registers independent permission storage and the tenant/session pair. Returns safe startup labels.</summary>
    public static (string Provider, string PermissionProvider, bool Enabled) AddConfiguredCaches(
        this IServiceCollection services, IConfiguration configuration, string environment, string contentRoot)
    {
        ConfigureKeyRing(services, configuration, contentRoot);
        var provider = configuration[$"{Section}:Provider"] ?? PermissionCacheConstants.MemoryProvider;
        var shared = IsRedis(provider);
        if (!shared && !string.Equals(provider, PermissionCacheConstants.MemoryProvider, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(InvalidProvider);

        var permissions = configuration.GetSection(PermissionCacheOptions.SectionName).Get<PermissionCacheOptions>() ?? new();
        var memoryPermissions = string.Equals(permissions.Provider, PermissionCacheConstants.MemoryProvider, StringComparison.OrdinalIgnoreCase);
        var redisPermissions = permissions.Enabled && IsRedis(permissions.Provider) && PermissionCacheConstants.AllowCrossRequestReuse;

        services.AddMemoryCache();
        if (shared)
        {
            services.AddSingleton<ITenantConnectionCache, RedisTenantConnectionCache>();
            services.AddScoped<ITenantConnectionResolver, RedisTenantConnectionResolver>();
        }
        else
        {
            services.AddDistributedMemoryCache();
            services.AddSingleton<ITenantConnectionCache, TenantConnectionCache>();
            services.AddScoped<ITenantConnectionResolver, TenantConnectionResolver>();
        }

        if (redisPermissions)
            services.AddSingleton<IPermissionCacheStore, RedisPermissionCacheStore>();
        else if (memoryPermissions)
            services.AddSingleton<IPermissionCacheStore, MemoryPermissionCacheStore>();
        else
            services.AddSingleton<IPermissionCacheStore, DisabledPermissionCacheStore>();

        if (shared || redisPermissions)
            RegisterRedisCaches(services, ReadSettings(configuration, environment, shared), shared);

        var localPermissionProvider = memoryPermissions ? PermissionCacheConstants.MemoryProvider : PermissionCacheConstants.DisabledProvider;
        return (shared ? Redis : PermissionCacheConstants.MemoryProvider,
            redisPermissions ? Redis : localPermissionProvider,
            redisPermissions || (memoryPermissions && permissions.Enabled && PermissionCacheConstants.AllowCrossRequestReuse));
    }

    #region Private Helpers
    private static void RegisterRedisCaches(IServiceCollection services, RedisSettings settings, bool shared)
    {
        services.AddSingleton(settings);
        services.AddSingleton<RedisOperations>();
        if (shared)
        {
            services.AddStackExchangeRedisCache(settings.Configure);
            return;
        }

        // The unkeyed distributed cache must remain local for session.
        var options = new RedisCacheOptions();
        settings.Configure(options);
        services.AddSingleton(_ => new RedisCache(Options.Create(options)));
    }

    private static void ConfigureKeyRing(IServiceCollection services, IConfiguration configuration, string contentRoot)
    {
        var path = configuration[RingSetting];
        var name = configuration[AppSetting];
        if (path == null && name == null)
            return;

        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(name) || !Path.IsPathFullyQualified(path)
            || !Directory.Exists(path)
            || Path.GetFullPath(path).StartsWith(Path.TrimEndingDirectorySeparator(contentRoot), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(InvalidRing);

        services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(path)).SetApplicationName(name);
    }

    private static bool IsRedis(string? provider) => string.Equals(provider, Redis, StringComparison.OrdinalIgnoreCase);

    private static RedisSettings ReadSettings(IConfiguration configuration, string environment, bool shared)
    {
        try
        {
            var options = configuration.GetSection($"{Section}:{Redis}").Get<RedisSettings>() ?? new();
            var connection = ConfigurationOptions.Parse(configuration.GetConnectionString(Redis) ?? string.Empty);
            ValidateRedisSettings(connection, options, environment);

            if (shared)
            {
                var sliding = configuration.GetValue(SlidingSetting, SlidingMinutes);
                var absolute = configuration.GetValue(AbsoluteSetting, AbsoluteMinutes);
                if (sliding is <= 0 or > MaxMinutes || absolute is <= 0 or > MaxMinutes)
                    throw new InvalidOperationException(InvalidConfiguration);
                options.Sliding = TimeSpan.FromMinutes(sliding);
                options.Absolute = TimeSpan.FromMinutes(absolute);
            }

            connection.AbortOnConnectFail = false;
            connection.ConnectTimeout = options.ConnectTimeoutMilliseconds;
            connection.AsyncTimeout = connection.SyncTimeout = options.OperationTimeoutMilliseconds;
            connection.ConnectRetry = options.ConnectRetry;
            connection.BacklogPolicy = BacklogPolicy.FailFast;
            connection.IncludeDetailInExceptions = false;
            options.Initialize(connection, environment);
            return options;
        }
        catch (Exception error) when (error is ArgumentException or FormatException or InvalidOperationException
            or OverflowException or NotSupportedException or RedisException or RegexMatchTimeoutException)
        {
            throw new InvalidOperationException(InvalidConfiguration);
        }
    }

    private static void ValidateRedisSettings(ConfigurationOptions connection, RedisSettings options, string environment)
    {
        if (connection.EndPoints.Count == 0 || connection.EndPoints.Any(endpoint => endpoint switch
            {
                System.Net.DnsEndPoint dns => dns.Port == 0 || Uri.CheckHostName(dns.Host) == UriHostNameType.Unknown,
                System.Net.IPEndPoint ip => ip.Port == 0,
                _ => true
            })
            || !Regex.IsMatch(options.InstanceName, PrefixPattern, RegexOptions.None, SettingsRegexTimeout)
            || !Regex.IsMatch(options.CacheGeneration, Identifier, RegexOptions.None, SettingsRegexTimeout)
            || !Regex.IsMatch(environment, Identifier, RegexOptions.None, SettingsRegexTimeout)
            || options.ConnectTimeoutMilliseconds is <= 0 or > MaxTimeout
            || options.OperationTimeoutMilliseconds is <= 0 or > MaxTimeout
            || options.ConnectRetry is < 0 or > MaxRetries)
            throw new InvalidOperationException(InvalidConfiguration);
    }
    #endregion
}

/// <summary>Typed Redis options and a shared asynchronous connection owned by the distributed cache.</summary>
internal sealed class RedisSettings
{
    #region Fields & Constants
    private readonly object _gate = new();
    private ConfigurationOptions _configuration = null!;
    private Task<ConnectionMultiplexer>? _connection;
    #endregion

    #region Properties
    /// <summary>Unique application prefix ending in a colon.</summary>
    public string InstanceName { get; set; } = Instance;
    /// <summary>Deployment epoch, independent of the permission generation.</summary>
    public string CacheGeneration { get; set; } = Generation;
    /// <summary>Connection attempt budget.</summary>
    public int ConnectTimeoutMilliseconds { get; set; } = ConnectTimeout;
    /// <summary>Command budget.</summary>
    public int OperationTimeoutMilliseconds { get; set; } = OperationTimeout;
    /// <summary>Initial retry count.</summary>
    public int ConnectRetry { get; set; } = Retries;
    internal string Prefix { get; private set; } = string.Empty;
    internal TimeSpan Absolute { get; set; }
    internal TimeSpan Sliding { get; set; }
    #endregion

    #region Public Methods
    internal void Initialize(ConfigurationOptions configuration, string environment)
    {
        _configuration = configuration;
        Prefix = $"{InstanceName}{RedisConstants.Version}{environment}:{CacheGeneration}:";
    }

    internal void Configure(RedisCacheOptions options)
    {
        options.InstanceName = Prefix;
        options.ConnectionMultiplexerFactory = ConnectAsync;
    }

    internal async Task<IConnectionMultiplexer> ConnectAsync()
    {
        Task<ConnectionMultiplexer> pending;
        lock (_gate)
        {
            if (_connection == null || _connection.IsFaulted || _connection.IsCanceled)
                _connection = ConnectionMultiplexer.ConnectAsync(_configuration);
            pending = _connection;
        }
        return await pending.ConfigureAwait(false);
    }
    #endregion
}
