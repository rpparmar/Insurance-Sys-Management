using InsuranceSys.Domain.Permissions;

namespace Insurancesys.web.Models;

/// <summary>
/// One permission rendered on the Manage Permissions preview page.
/// </summary>
public sealed class PermissionItemViewModel
{
    /// <summary>Stable permission code.</summary>
    public required string Code { get; init; }

    /// <summary>Label shown beside the checkbox.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Short explanation used as a tooltip.</summary>
    public required string Description { get; init; }

    /// <summary>Matrix column or advanced placement.</summary>
    public required PermissionAction Action { get; init; }

    /// <summary>Standard matrix cell or advanced section.</summary>
    public required PermissionCategory Category { get; init; }

    /// <summary>Order within the module.</summary>
    public required int DisplayOrder { get; init; }

    /// <summary>True when this permission is currently granted to the role.</summary>
    public bool IsSelected { get; init; }

    /// <summary>Catalogue tooltip that lists prerequisite display names, if any.</summary>
    public string? DependencyDescription { get; init; }

    /// <summary>True when this granted permission is missing one or more prerequisites.</summary>
    public bool HasMissingDependencies { get; init; }
}
