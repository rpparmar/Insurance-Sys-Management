using InsuranceSys.Application.DTO;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Keeps cookie login and access-denied redirects for ordinary pages.
/// Opted-in AJAX, DataTables, and API callers receive status codes instead.
/// </summary>
public sealed class PermissionCookieAuthenticationEvents : CookieAuthenticationEvents
{
    /// <inheritdoc />
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (ShouldWriteMachineReadableFailure(context.HttpContext))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return PermissionAuthorizationResponseWriter.WriteFailureAsync(
                context.HttpContext,
                PermissionDecision.FromOutcome(
                    PermissionDecisionOutcome.Unauthenticated,
                    string.Empty,
                    string.Empty));
        }

        return base.RedirectToLogin(context);
    }

    /// <inheritdoc />
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (ShouldWriteMachineReadableFailure(context.HttpContext))
        {
            return PermissionAuthorizationResponseWriter.WriteFailureAsync(
                context.HttpContext,
                PermissionAuthorizationResponseWriter.GetStoredDecision(context.HttpContext));
        }

        return base.RedirectToAccessDenied(context);
    }

    private static bool ShouldWriteMachineReadableFailure(HttpContext httpContext) =>
        PermissionRequestClassifier.IsPermissionEndpoint(httpContext)
        && PermissionRequestClassifier.PrefersMachineReadableResponse(httpContext);
}
