namespace InsuranceSys.Application.DTO;

/// <summary>
/// Server-side create or edit selection for a combined action.
/// The browser cannot supply the permission code through this type.
/// </summary>
public sealed class PermissionOperationSelection
{
    /// <summary>True when validated action semantics identify a create.</summary>
    public bool IsCreate { get; init; }

    /// <summary>True when validated action semantics identify an edit.</summary>
    public bool IsEdit { get; init; }

    /// <summary>Catalogue code required for create.</summary>
    public string CreatePermissionCode { get; init; } = string.Empty;

    /// <summary>Catalogue code required for edit.</summary>
    public string EditPermissionCode { get; init; } = string.Empty;
}
