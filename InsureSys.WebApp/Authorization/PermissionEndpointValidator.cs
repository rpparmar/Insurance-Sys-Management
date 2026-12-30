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

        var endpointSources = app.Services.GetRequiredService<IEnumerable<EndpointDataSource>>();
        foreach (var endpoint in endpointSources.SelectMany(source => source.Endpoints))
        {
            foreach (var attribute in endpoint.Metadata.GetOrderedMetadata<RequirePermissionAttribute>())
            {
                if (string.IsNullOrWhiteSpace(attribute.PermissionCode))
                {
                    throw new InvalidOperationException(
                        string.Format(
                            PermissionAuthorizationMessages.StartupEmptyPermission,
                            endpoint.DisplayName));
                }

                if (!PermissionCatalog.Exists(attribute.PermissionCode))
                {
                    throw new InvalidOperationException(
                        string.Format(
                            PermissionAuthorizationMessages.StartupUnknownPermission,
                            endpoint.DisplayName,
                            attribute.PermissionCode));
                }
            }

            foreach (var authorizeData in endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>())
            {
                if (!PermissionPolicyNames.IsPermissionPolicy(authorizeData.Policy)
                    || string.Equals(
                        authorizeData.Policy,
                        PermissionAuthorizationConstants.InvalidPolicyName,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                var permissionCode = authorizeData.Policy![PermissionAuthorizationConstants.PolicyPrefix.Length..];
                if (!PermissionCatalog.Exists(permissionCode))
                {
                    throw new InvalidOperationException(
                        string.Format(
                            PermissionAuthorizationMessages.StartupUnknownPermission,
                            endpoint.DisplayName,
                            permissionCode));
                }
            }
        }

        var accessDenied = endpointSources
            .SelectMany(source => source.Endpoints)
            .Any(endpoint =>
                endpoint.DisplayName?.Contains("AccessDenied", StringComparison.OrdinalIgnoreCase) == true
                || (endpoint is RouteEndpoint routeEndpoint
                    && routeEndpoint.RoutePattern.RawText?.Contains("AccessDenied", StringComparison.OrdinalIgnoreCase) == true));

        if (!accessDenied)
            throw new InvalidOperationException(PermissionAuthorizationMessages.StartupAccessDeniedMissing);
    }
}
