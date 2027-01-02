namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Immutable catalogue metadata for one application module and its permissions.
/// </summary>
public sealed class PermissionModuleDefinition
{
    /// <summary>Stable module key used by lookups.</summary>
    public required string ModuleKey { get; init; }

    /// <summary>Label shown on the permission matrix.</summary>
    public required string DisplayName { get; init; }

    /// <summary>Short explanation of the module.</summary>
    public required string Description { get; init; }

    /// <summary>Metronic-compatible icon class.</summary>
    public required string IconClass { get; init; }

    /// <summary>Order of the module on the matrix.</summary>
    public required int DisplayOrder { get; init; }

    /// <summary>Logical group key used to render understated section headers.</summary>
    public required string GroupKey { get; init; }

    /// <summary>Logical group label shown above the first module in the group.</summary>
    public required string GroupDisplayName { get; init; }

    /// <summary>Permissions that belong to this module, in display order.</summary>
    public required IReadOnlyList<PermissionDefinition> Permissions { get; init; }
}
