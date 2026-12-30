namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Shared recognized role grants. Individual employee decisions are not stored here.
/// </summary>
public sealed class RoleGrantSnapshot
{
    /// <summary>Bound cache metadata.</summary>
    public required PermissionCacheEntryMetadata Metadata { get; init; }

    /// <summary>Agency role id.</summary>
    public int RoleId { get; init; }

    /// <summary>Hex-encoded role RowVersion.</summary>
    public required string RoleRowVersionHex { get; init; }

    /// <summary>Recognized catalogue codes granted to the role.</summary>
    public required IReadOnlyList<string> RecognizedGrantCodes { get; init; }
}
