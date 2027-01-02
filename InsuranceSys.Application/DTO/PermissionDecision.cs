namespace InsuranceSys.Application.DTO;

/// <summary>
/// One current-user permission decision. Only <see cref="PermissionDecisionOutcome.Allowed"/> authorizes a protected operation.
/// </summary>
public sealed class PermissionDecision
{
    /// <summary>Decision outcome.</summary>
    public PermissionDecisionOutcome Outcome { get; init; }

    /// <summary>Catalogue code that was checked, when one was supplied.</summary>
    public string PermissionCode { get; init; } = string.Empty;

    /// <summary>Non-sensitive reason used for logs and diagnostics.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>True only when the protected operation may run.</summary>
    public bool IsAllowed => Outcome == PermissionDecisionOutcome.Allowed;

    /// <summary>Creates an allowed decision.</summary>
    public static PermissionDecision Allow(string permissionCode) => new()
    {
        Outcome = PermissionDecisionOutcome.Allowed,
        PermissionCode = permissionCode,
        Reason = nameof(PermissionDecisionOutcome.Allowed)
    };

    /// <summary>Creates a denied decision.</summary>
    public static PermissionDecision Deny(string permissionCode, string reason) => new()
    {
        Outcome = PermissionDecisionOutcome.Denied,
        PermissionCode = permissionCode,
        Reason = reason
    };

    /// <summary>Creates a decision for the supplied non-allow outcome.</summary>
    public static PermissionDecision FromOutcome(
        PermissionDecisionOutcome outcome,
        string permissionCode,
        string reason) => new()
    {
        Outcome = outcome,
        PermissionCode = permissionCode,
        Reason = reason
    };
}
