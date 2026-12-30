namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Shared role grants for one role version. Individual employee decisions are not stored here.
/// </summary>
public sealed class RoleGrantSnapshot
{
    /// <summary>Bound cache metadata.</summary>
    public required PermissionCacheEntryMetadata Metadata { get; init; }

    /// <summary>Agency role id.</summary>
    public int RoleId { get; init; }

    /// <summary>Hex-encoded role RowVersion.</summary>
    public required string RoleRowVersionHex { get; init; }

    /// <summary>Whether the role is currently active.</summary>
    public bool IsActive { get; init; }

    /// <summary>Stored grant codes, including obsolete codes that remain in the database.</summary>
    public required IReadOnlyList<string> StoredGrantCodes { get; init; }
}
