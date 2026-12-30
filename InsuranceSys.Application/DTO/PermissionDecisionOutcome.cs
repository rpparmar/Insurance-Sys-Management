namespace InsuranceSys.Application.DTO;

/// <summary>
/// Result of one current-user permission check.
/// </summary>
public enum PermissionDecisionOutcome
{
    /// <summary>The current caller holds the requested catalogue permission.</summary>
    Allowed = 0,

    /// <summary>The current caller does not hold the requested permission.</summary>
    Denied = 1,

    /// <summary>The caller is not signed in.</summary>
    Unauthenticated = 2,

    /// <summary>The signed-in identity could not be verified.</summary>
    InvalidIdentity = 3,

    /// <summary>The permission code is missing or not in the catalogue.</summary>
    UnknownPermission = 4,

    /// <summary>Lookup failed. The protected operation must not run.</summary>
    Unavailable = 5,

    /// <summary>A combined create or edit action could not select one operation.</summary>
    AmbiguousOperation = 6
}
