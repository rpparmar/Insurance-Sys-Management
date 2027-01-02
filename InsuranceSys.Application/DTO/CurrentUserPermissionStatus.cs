namespace InsuranceSys.Application.DTO;

/// <summary>
/// Outcome of evaluating the current authenticated caller.
/// </summary>
public enum CurrentUserPermissionStatus
{
    /// <summary>The caller is not signed in.</summary>
    Unauthenticated = 0,

    /// <summary>The signed-in identity could not be verified.</summary>
    InvalidIdentity = 1,

    /// <summary>The caller is SuperAdmin and has no tenant business access.</summary>
    NoTenantAccess = 2,

    /// <summary>The caller is a verified AgencyAdmin of the current agency.</summary>
    AgencyAdmin = 3,

    /// <summary>The caller is an eligible Agent with a resolved effective set.</summary>
    EligibleAgent = 4,

    /// <summary>The Agent is authenticated but has no protected business access.</summary>
    IneligibleAgent = 5,

    /// <summary>Membership or permission lookup failed. This is not an empty grant.</summary>
    Unavailable = 6
}
