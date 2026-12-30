namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// One missing prerequisite found while validating a selected permission collection.
/// </summary>
public sealed class PermissionDependencyViolation
{
    /// <summary>Selected permission that is missing a prerequisite.</summary>
    public required string PermissionCode { get; init; }

    /// <summary>Display name of the dependent permission.</summary>
    public required string PermissionDisplayName { get; init; }

    /// <summary>Prerequisite that is not in the selection.</summary>
    public required string MissingPermissionCode { get; init; }

    /// <summary>Display name of the missing prerequisite.</summary>
    public required string MissingPermissionDisplayName { get; init; }

    /// <summary>Module key of the dependent permission.</summary>
    public required string ModuleKey { get; init; }

    /// <summary>Module display name of the dependent permission.</summary>
    public required string ModuleDisplayName { get; init; }
}
