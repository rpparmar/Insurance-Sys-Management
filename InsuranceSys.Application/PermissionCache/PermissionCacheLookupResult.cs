namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Result of one permission cache lookup. A miss, disabled provider, or fault never carries a grant.
/// </summary>
/// <typeparam name="TSnapshot">Immutable snapshot type.</typeparam>
public sealed class PermissionCacheLookupResult<TSnapshot>
    where TSnapshot : class
{
    /// <summary>Lookup outcome.</summary>
    public PermissionCacheLookupStatus Status { get; init; }

    /// <summary>Validated snapshot when <see cref="Status"/> is <see cref="PermissionCacheLookupStatus.Hit"/>.</summary>
    public TSnapshot? Snapshot { get; init; }

    /// <summary>Creates a hit result.</summary>
    public static PermissionCacheLookupResult<TSnapshot> Hit(TSnapshot snapshot) =>
        new() { Status = PermissionCacheLookupStatus.Hit, Snapshot = snapshot };

    /// <summary>Creates a miss result.</summary>
    public static PermissionCacheLookupResult<TSnapshot> Miss() =>
        new() { Status = PermissionCacheLookupStatus.Miss };

    /// <summary>Creates a disabled result.</summary>
    public static PermissionCacheLookupResult<TSnapshot> Disabled() =>
        new() { Status = PermissionCacheLookupStatus.Disabled };

    /// <summary>Creates an unavailable result.</summary>
    public static PermissionCacheLookupResult<TSnapshot> Unavailable() =>
        new() { Status = PermissionCacheLookupStatus.Unavailable };

    /// <summary>Creates an invalid-payload result.</summary>
    public static PermissionCacheLookupResult<TSnapshot> InvalidPayload() =>
        new() { Status = PermissionCacheLookupStatus.InvalidPayload };
}
