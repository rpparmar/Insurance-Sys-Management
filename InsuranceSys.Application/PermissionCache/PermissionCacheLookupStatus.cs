namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Distinct permission cache lookup outcomes. A fault is never treated as an Allow.
/// </summary>
public enum PermissionCacheLookupStatus
{
    /// <summary>A validated snapshot was found.</summary>
    Hit = 1,

    /// <summary>No snapshot exists for the requested key.</summary>
    Miss = 2,

    /// <summary>Cross-request reuse is off or the provider is Disabled.</summary>
    Disabled = 3,

    /// <summary>The provider failed. Callers must use a fresh authorized read.</summary>
    Unavailable = 4,

    /// <summary>The stored payload failed metadata or version checks and must be ignored.</summary>
    InvalidPayload = 5
}
