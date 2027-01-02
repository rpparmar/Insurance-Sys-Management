using System.Collections.Frozen;

namespace InsuranceSys.Application.DTO;

/// <summary>
/// Request-scoped permission snapshot for the current authenticated caller.
/// The grant set stays on the server and is not a browser projection.
/// </summary>
public sealed class CurrentUserPermissionSnapshot
{
    /// <summary>Evaluation status for the current caller.</summary>
    public CurrentUserPermissionStatus Status { get; init; }

    /// <summary>True when the snapshot was built from an authenticated principal.</summary>
    public bool IsAuthenticated { get; init; }

    /// <summary>True when the snapshot was built from ambiguous identity claims.</summary>
    public bool IsAmbiguous { get; init; }

    /// <summary>Master AgencyUsers.UserId when the identity was read.</summary>
    public int? UserId { get; init; }

    /// <summary>Master AgencyDetails.AgencyId when the identity was read.</summary>
    public int? AgencyId { get; init; }

    /// <summary>Platform role used for the decision.</summary>
    public string RoleName { get; init; } = string.Empty;

    /// <summary>Authentication scheme used for the decision.</summary>
    public string AuthenticationScheme { get; init; } = string.Empty;

    /// <summary>Effective catalogue codes for this caller. Empty when the caller has no protected access.</summary>
    public FrozenSet<string> EffectivePermissions { get; init; } = FrozenSet<string>.Empty;

    /// <summary>True when a later check may use set lookup against <see cref="EffectivePermissions"/>.</summary>
    public bool CanEvaluatePermissions =>
        Status is CurrentUserPermissionStatus.AgencyAdmin or CurrentUserPermissionStatus.EligibleAgent;

    /// <summary>True when this snapshot belongs to the supplied caller.</summary>
    public bool Matches(AuthenticatedCaller caller) =>
        caller.IsAuthenticated == IsAuthenticated
        && caller.IsAmbiguous == IsAmbiguous
        && caller.UserId == UserId
        && caller.AgencyId == AgencyId
        && string.Equals(caller.RoleName, RoleName, StringComparison.Ordinal)
        && string.Equals(caller.AuthenticationScheme, AuthenticationScheme, StringComparison.Ordinal);
}
