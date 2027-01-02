using InsuranceSys.Application.Constants;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Fails startup when an endpoint declares missing or unregistered permission metadata.
/// </summary>
public static class PermissionEndpointValidator
{
    /// <summary>
    /// Validates mapped permission attributes and the configured Access Denied route.
    /// </summary>
    public static void Validate(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var endpointSources = ((IEndpointRouteBuilder)app).DataSources;
        var hasAccessDenied = false;

        foreach (var endpoint in endpointSources.SelectMany(source => source.Endpoints))
        {
            ValidatePermissionMetadata(endpoint);

            hasAccessDenied = hasAccessDenied
                || endpoint.DisplayName?.Contains("AccessDenied", StringComparison.OrdinalIgnoreCase) == true
                || (endpoint is RouteEndpoint routeEndpoint
                    && routeEndpoint.RoutePattern.RawText?.Contains("AccessDenied", StringComparison.OrdinalIgnoreCase) == true);
        }

        if (!hasAccessDenied)
            throw new InvalidOperationException(PermissionAuthorizationMessages.StartupAccessDeniedMissing);
    }

    private static void ValidatePermissionMetadata(Endpoint endpoint)
    {
        var attributes = endpoint.Metadata.GetOrderedMetadata<RequirePermissionAttribute>();
        for (var index = 0; index < attributes.Count; index++)
        {
            var permissionCode = attributes[index].PermissionCode;
            if (string.IsNullOrWhiteSpace(permissionCode))
            {
                throw new InvalidOperationException(string.Format(
                    PermissionAuthorizationMessages.StartupEmptyPermission,
                    endpoint.DisplayName));
            }

            ValidateRegisteredPermission(endpoint, permissionCode);
        }

        var authorizationMetadata = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        for (var index = 0; index < authorizationMetadata.Count; index++)
        {
            var policy = authorizationMetadata[index].Policy;
            if (!PermissionPolicyNames.IsPermissionPolicy(policy)
                || string.Equals(policy, PermissionAuthorizationConstants.InvalidPolicyName, StringComparison.Ordinal))
            {
                continue;
            }

            var permissionCode = policy![PermissionAuthorizationConstants.PolicyPrefix.Length..];
            ValidateRegisteredPermission(endpoint, permissionCode);
        }
    }

    private static void ValidateRegisteredPermission(Endpoint endpoint, string permissionCode)
    {
        if (!PermissionCatalog.Exists(permissionCode))
        {
            throw new InvalidOperationException(string.Format(
                PermissionAuthorizationMessages.StartupUnknownPermission,
                endpoint.DisplayName,
                permissionCode));
        }
    }
}
