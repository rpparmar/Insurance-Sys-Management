using InsuranceSys.Application.Constants;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authorization;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Registers catalogue permission policies and the authorization handler.
/// </summary>
public static class PermissionAuthorizationServiceCollectionExtensions
{
    /// <summary>
    /// Adds one namespaced policy per catalogue permission and a deny policy for invalid metadata.
    /// Existing default and fallback policies are left unchanged.
    /// </summary>
    public static IServiceCollection AddPermissionAuthorization(this IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, PermissionAuthorizationMiddlewareResultHandler>();
        services.AddAuthorization(options =>
        {
            foreach (var permission in PermissionCatalog.AllPermissions)
            {
                options.AddPolicy(PermissionPolicyNames.For(permission.Code), policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.AddRequirements(new PermissionRequirement(permission.Code));
                });
            }

            options.AddPolicy(PermissionAuthorizationConstants.InvalidPolicyName, policy =>
            {
                policy.RequireAssertion(_ => false);
            });
        });

        return services;
    }
}
