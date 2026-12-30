namespace InsuranceSys.Application.Constants;

/// <summary>
/// Sanitized permission cache log and failure messages. These texts never include tokens or connection strings.
/// </summary>
public static class PermissionCacheMessages
{
    /// <summary>Tenant routing could not be verified against the current Master registration.</summary>
    public const string TenantBindingUnavailable = "Permission resolution stopped because tenant routing could not be verified.";

    /// <summary>Assignment versions changed while grants or overrides were loading.</summary>
    public const string InconsistentSnapshot = "Permission resolution stopped because the assignment changed during the read.";

    /// <summary>Cache eviction failed after a committed write. The write itself succeeded.</summary>
    public const string EvictionFailed = "Permission cache eviction failed after a committed write. Hits: {HitCount}. Misses: {MissCount}.";

    /// <summary>Shared cache lookup failed and the resolver fell back to storage.</summary>
    public const string CacheFallback = "Permission cache lookup was unavailable. The resolver used authoritative storage. Hits: {HitCount}. Misses: {MissCount}.";
}
