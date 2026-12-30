namespace InsuranceSys.Application.Constants;

/// <summary>
/// Stable names used by the Phase 11C permission authorization framework.
/// </summary>
public static class PermissionAuthorizationConstants
{
    /// <summary>Prefix for a catalogue permission policy name.</summary>
    public const string PolicyPrefix = "Permission:";

    /// <summary>Policy used when permission metadata is missing, empty, or unregistered.</summary>
    public const string InvalidPolicyName = "Permission:Invalid";

    /// <summary>HttpContext item that stores the last current-user permission decision.</summary>
    public const string DecisionItemKey = "InsureSys.PermissionDecision";

    /// <summary>JSON property for a machine-readable authorization outcome.</summary>
    public const string OutcomePropertyName = "outcome";

    /// <summary>JSON property for a safe authorization message.</summary>
    public const string MessagePropertyName = "message";

    /// <summary>Machine-readable outcome for an unauthenticated caller.</summary>
    public const string UnauthenticatedOutcome = "unauthenticated";

    /// <summary>Machine-readable outcome for an authenticated denial.</summary>
    public const string ForbiddenOutcome = "forbidden";

    /// <summary>Machine-readable outcome when permission lookup is unavailable.</summary>
    public const string UnavailableOutcome = "unavailable";

    /// <summary>Header that marks an XMLHttpRequest caller.</summary>
    public const string RequestedWithHeaderName = "X-Requested-With";

    /// <summary>XMLHttpRequest header value.</summary>
    public const string XmlHttpRequestValue = "XMLHttpRequest";

    /// <summary>Authorization header scheme used by bearer API callers.</summary>
    public const string BearerSchemePrefix = "Bearer ";

    /// <summary>DataTables draw parameter used only as a response-format hint.</summary>
    public const string DataTablesDrawKey = "draw";

    /// <summary>JSON accept type used only as a response-format hint.</summary>
    public const string JsonMediaType = "application/json";

    /// <summary>Operation identifier written to authorization logs.</summary>
    public const string CheckOperationName = "PermissionCheck";
}
