using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Evaluates a catalogue permission through the current-user decision service.
/// </summary>
public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ILogger<PermissionAuthorizationHandler> _logger;

    /// <summary>
    /// Creates the handler.
    /// </summary>
    public PermissionAuthorizationHandler(ILogger<PermissionAuthorizationHandler> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var httpContext = ResolveHttpContext(context.Resource);
        if (httpContext == null)
        {
            context.Fail();
            return;
        }

        if (string.IsNullOrWhiteSpace(requirement.PermissionCode)
            || !PermissionCatalog.Exists(requirement.PermissionCode))
        {
            StoreDecision(
                httpContext,
                PermissionDecision.FromOutcome(
                    PermissionDecisionOutcome.UnknownPermission,
                    requirement.PermissionCode,
                    PermissionAuthorizationMessages.UnknownPermission));
            LogFailure(httpContext, requirement.PermissionCode, PermissionAuthorizationMessages.UnknownPermission);
            context.Fail();
            return;
        }

        var permissionService = httpContext.RequestServices.GetRequiredService<ICurrentUserPermissionService>();
        var decision = await permissionService
            .CheckAsync(requirement.PermissionCode, httpContext.RequestAborted)
            .ConfigureAwait(false);
        StoreDecision(httpContext, decision);

        if (decision.IsAllowed)
        {
            context.Succeed(requirement);
            return;
        }

        LogFailure(httpContext, requirement.PermissionCode, decision.Reason);
        context.Fail();
    }

    private static HttpContext? ResolveHttpContext(object? resource) =>
        resource switch
        {
            HttpContext httpContext => httpContext,
            AuthorizationFilterContext filterContext => filterContext.HttpContext,
            _ => null
        };

    private static void StoreDecision(HttpContext httpContext, PermissionDecision decision)
    {
        httpContext.Items[PermissionAuthorizationConstants.DecisionItemKey] = decision;
    }

    private void LogFailure(HttpContext httpContext, string permissionCode, string reason)
    {
        _logger.LogWarning(
            "{Operation} denied for {Permission} because {Reason}. TraceId: {TraceId}",
            PermissionAuthorizationConstants.CheckOperationName,
            permissionCode,
            reason,
            httpContext.TraceIdentifier);
    }
}
