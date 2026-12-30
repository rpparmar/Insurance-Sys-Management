namespace InsuranceSys.Application.Constants;

/// <summary>
/// Opt-in Razor attribute names used by the Phase 11D permission tag helpers.
/// </summary>
public static class PermissionPresentationConstants
{
    /// <summary>Requires one catalogue permission before the annotated element is rendered.</summary>
    public const string PermissionAttributeName = "ins-permission";

    /// <summary>Requires every supplied catalogue permission before the annotated element is rendered.</summary>
    public const string PermissionAllAttributeName = "ins-permission-all";

    /// <summary>Shows a presentational group when at least one supplied catalogue permission is allowed.</summary>
    public const string PermissionAnyAttributeName = "ins-permission-any";

    /// <summary>Runs after built-in anchor and form tag helpers so allowed markup keeps generated attributes.</summary>
    public const int TagHelperOrder = 1000;
}
