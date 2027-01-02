namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Outcome of validating a selected permission collection against catalogue prerequisites.
/// </summary>
public sealed class PermissionDependencyValidationResult
{
    /// <summary>Creates a result for the supplied violations.</summary>
    public PermissionDependencyValidationResult(IReadOnlyList<PermissionDependencyViolation> violations)
    {
        Violations = violations;
    }

    /// <summary>Missing prerequisite pairs. Empty when the selection is valid.</summary>
    public IReadOnlyList<PermissionDependencyViolation> Violations { get; }

    /// <summary>True when every selected permission has its direct and transitive prerequisites.</summary>
    public bool IsValid => Violations.Count == 0;
}
