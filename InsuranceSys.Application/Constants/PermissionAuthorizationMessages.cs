namespace InsuranceSys.Application.Constants;

/// <summary>
/// Safe permission authorization messages. These texts never include grants, tokens, or personal data.
/// </summary>
public static class PermissionAuthorizationMessages
{
    /// <summary>Caller is not signed in.</summary>
    public const string Unauthenticated = "Authentication is required.";

    /// <summary>Caller is signed in but is not allowed to perform the operation.</summary>
    public const string Forbidden = "You do not have permission to perform this operation.";

    /// <summary>Permission lookup failed and the protected operation was not run.</summary>
    public const string Unavailable = "Permission lookup is temporarily unavailable.";

    /// <summary>Permission metadata is missing, empty, or not in the catalogue.</summary>
    public const string UnknownPermission = "The requested permission is not registered.";

    /// <summary>Authenticated identity is missing, ambiguous, or contradicts Master membership.</summary>
    public const string InvalidIdentity = "The signed-in identity could not be verified.";

    /// <summary>Create and edit were both selected or neither was selected.</summary>
    public const string AmbiguousOperation = "The requested operation could not be determined.";

    /// <summary>Startup found a permission attribute whose code is not in the catalogue.</summary>
    public const string StartupUnknownPermission = "Permission authorization startup failed because endpoint '{Endpoint}' requires unregistered permission '{Permission}'.";

    /// <summary>Startup found empty permission metadata.</summary>
    public const string StartupEmptyPermission = "Permission authorization startup failed because endpoint '{Endpoint}' has empty permission metadata.";

    /// <summary>Startup could not find the configured access-denied route.</summary>
    public const string StartupAccessDeniedMissing = "Permission authorization startup failed because the Access Denied route is missing.";
}
