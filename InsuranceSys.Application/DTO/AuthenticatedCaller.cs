namespace InsuranceSys.Application.DTO;

/// <summary>
/// Trusted caller identity read from the authenticated server context.
/// Client-supplied employee ids are never stored here.
/// </summary>
public sealed class AuthenticatedCaller
{
    /// <summary>True when the current principal is authenticated.</summary>
    public bool IsAuthenticated { get; init; }

    /// <summary>True when identity claims are missing, duplicated, or contradictory.</summary>
    public bool IsAmbiguous { get; init; }

    /// <summary>Master AgencyUsers.UserId from the authenticated principal.</summary>
    public int? UserId { get; init; }

    /// <summary>Master AgencyDetails.AgencyId from the authenticated principal.</summary>
    public int? AgencyId { get; init; }

    /// <summary>Platform role name from the authenticated principal.</summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>Authentication scheme that produced the principal.</summary>
    public string AuthenticationScheme { get; init; } = string.Empty;

    /// <summary>Creates an unauthenticated caller.</summary>
    public static AuthenticatedCaller Unauthenticated() => new();
}
