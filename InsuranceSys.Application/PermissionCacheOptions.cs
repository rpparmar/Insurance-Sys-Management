using InsuranceSys.Application.Constants;

namespace InsuranceSys.Application;

/// <summary>
/// Non-secret permission cache settings bound from the PermissionCache configuration section.
/// </summary>
public sealed class PermissionCacheOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = PermissionCacheConstants.SectionName;

    /// <summary>
    /// Requested activation switch. Reuse stays off unless this is true and Provider is Memory or Redis.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>Provider name. Supported values are Memory, Redis and Disabled.</summary>
    public string Provider { get; set; } = PermissionCacheConstants.DisabledProvider;

    /// <summary>Maximum number of permission cache entries.</summary>
    public int Capacity { get; set; } = PermissionCacheConstants.DefaultCapacity;

    /// <summary>Absolute lifetime of a cache entry, in minutes.</summary>
    public int AbsoluteExpirationMinutes { get; set; } = PermissionCacheConstants.DefaultAbsoluteExpirationMinutes;

    /// <summary>Host environment name written into cache keys. Set at startup.</summary>
    public string EnvironmentName { get; set; } = string.Empty;

    /// <summary>Tenant configuration generation written into cache keys.</summary>
    public string TenantGeneration { get; set; } = PermissionCacheConstants.DefaultTenantGeneration;
}
