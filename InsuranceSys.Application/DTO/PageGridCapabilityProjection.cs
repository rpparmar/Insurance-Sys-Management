namespace InsuranceSys.Application.DTO;

/// <summary>
/// Page-level Edit and Delete flags for one opted-in grid.
/// The projection never carries grants, identity, or a token.
/// </summary>
public sealed class PageGridCapabilityProjection
{
    /// <summary>True only when the current caller holds the developer-selected Edit code.</summary>
    public bool CanEdit { get; init; }

    /// <summary>True only when the current caller holds the developer-selected Delete code.</summary>
    public bool CanDelete { get; init; }

    /// <summary>
    /// Creates a fail-closed projection. Both actions stay hidden.
    /// </summary>
    public static PageGridCapabilityProjection Denied() => new();
}
