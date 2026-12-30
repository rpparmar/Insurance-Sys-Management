namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Immutable catalogue metadata for one application permission.
/// Selection state is not stored here.
/// </summary>
public sealed class PermissionDefinition
{
    /// <summary>Stable permission code in Module.Operation form.</summary>
    public required string Code { get; init; }

    /// <summary>Label shown on the permission matrix.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Short explanation of the business operation.</summary>
    public required string Description { get; init; }

    /// <summary>Owning module key. Must match a registered module.</summary>
    public required string ModuleKey { get; init; }

    /// <summary>Matrix column or advanced placement.</summary>
    public required PermissionAction Action { get; init; }

    /// <summary>Standard matrix cell or advanced section.</summary>
    public required PermissionCategory Category { get; init; }

    /// <summary>Order within the module.</summary>
    public required int DisplayOrder { get; init; }

    /// <summary>
    /// Catalogue codes that must also be granted before this permission can be saved.
    /// Empty when the permission has no prerequisite.
    /// </summary>
    public IReadOnlyList<string> RequiredPermissions { get; init; } = [];
}
