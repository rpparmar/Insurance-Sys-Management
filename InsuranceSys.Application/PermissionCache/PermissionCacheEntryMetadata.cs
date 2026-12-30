namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Bound identity and version metadata stored with every permission cache snapshot.
/// Connection secrets and personal details are never included.
/// </summary>
public sealed class PermissionCacheEntryMetadata
{
    /// <summary>Host environment name.</summary>
    public required string EnvironmentName { get; init; }

    /// <summary>Application namespace.</summary>
    public required string ApplicationNamespace { get; init; }

    /// <summary>Cache payload format version.</summary>
    public int FormatVersion { get; init; }

    /// <summary>Permission catalogue fingerprint.</summary>
    public required string CatalogVersion { get; init; }

    /// <summary>Trusted agency id from authenticated server context.</summary>
    public int AgencyId { get; init; }

    /// <summary>Tenant identity. For this installation it is the same as <see cref="AgencyId"/>.</summary>
    public int TenantId { get; init; }

    /// <summary>Tenant configuration generation.</summary>
    public required string TenantGeneration { get; init; }

    /// <summary>Non-secret fingerprint of the current Master tenant routing registration.</summary>
    public required string TenantRoutingIdentity { get; init; }

    /// <summary>Snapshot kind.</summary>
    public PermissionCacheSnapshotKind Kind { get; init; }
}
