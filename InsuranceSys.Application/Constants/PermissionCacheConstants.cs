using DomainConstants = InsuranceSys.Domain.Constants;

namespace InsuranceSys.Application.Constants;

/// <summary>
/// Application aliases for permission cache configuration keys and defaults.
/// </summary>
public static class PermissionCacheConstants
{
    /// <summary>Configuration section that holds permission cache settings.</summary>
    public const string SectionName = DomainConstants.PermissionCache.SectionName;

    /// <summary>In-process memory provider name.</summary>
    public const string MemoryProvider = DomainConstants.PermissionCache.MemoryProvider;

    /// <summary>Explicit shared permission snapshot provider.</summary>
    public const string RedisProvider = "Redis";

    /// <summary>No-op provider name.</summary>
    public const string DisabledProvider = DomainConstants.PermissionCache.DisabledProvider;

    /// <summary>Application namespace written into every cache key.</summary>
    public const string ApplicationNamespace = DomainConstants.PermissionCache.ApplicationNamespace;

    /// <summary>Cache payload format version.</summary>
    public const int FormatVersion = DomainConstants.PermissionCache.FormatVersion;

    /// <summary>Maximum times a resolve retries when assignment versions change during hydration.</summary>
    public const int MaxHydrationAttempts = DomainConstants.PermissionCache.MaxHydrationAttempts;

    /// <summary>Default maximum number of permission cache entries.</summary>
    public const int DefaultCapacity = DomainConstants.PermissionCache.DefaultCapacity;

    /// <summary>Default absolute lifetime of a permission cache entry, in minutes.</summary>
    public const int DefaultAbsoluteExpirationMinutes = DomainConstants.PermissionCache.DefaultAbsoluteExpirationMinutes;

    /// <summary>Tenant configuration generation used until a later generation token exists.</summary>
    public const string DefaultTenantGeneration = DomainConstants.PermissionCache.DefaultTenantGeneration;

    /// <summary>
    /// Cross-request reuse is allowed when configuration enables an approved snapshot provider.
    /// The default configuration keeps reuse off.
    /// </summary>
    public const bool AllowCrossRequestReuse = true;
}
