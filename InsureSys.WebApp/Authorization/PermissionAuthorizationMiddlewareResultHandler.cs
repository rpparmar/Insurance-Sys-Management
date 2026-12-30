using InsuranceSys.Application.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Returns stable failure responses for opted-in permission endpoints.
/// Other endpoints keep the default challenge and forbid behaviour.
/// </summary>
public sealed class PermissionAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    /// <inheritdoc />
    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (!PermissionRequestClassifier.IsPermissionEndpoint(context)
            || authorizeResult.Succeeded)
        {
            await _defaultHandler.HandleAsync(next, context, policy, authorizeResult).ConfigureAwait(false);
            return;
        }

        var decision = PermissionAuthorizationResponseWriter.GetStoredDecision(context);
        if (authorizeResult.Challenged || context.User.Identity?.IsAuthenticated != true)
        {
            if (PermissionRequestClassifier.PrefersMachineReadableResponse(context))
            {
                await PermissionAuthorizationResponseWriter.WriteFailureAsync(
                    context,
                    decision ?? PermissionDecision.FromOutcome(
                        PermissionDecisionOutcome.Unauthenticated,
                        string.Empty,
                        string.Empty)).ConfigureAwait(false);
                return;
            }

            await _defaultHandler.HandleAsync(next, context, policy, authorizeResult).ConfigureAwait(false);
            return;
        }

        if (decision?.Outcome == PermissionDecisionOutcome.Unavailable)
        {
            if (PermissionRequestClassifier.PrefersMachineReadableResponse(context))
            {
                await PermissionAuthorizationResponseWriter.WriteFailureAsync(context, decision).ConfigureAwait(false);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsync(InsuranceSys.Application.Constants.PermissionAuthorizationMessages.Unavailable)
                .ConfigureAwait(false);
            return;
        }

        if (PermissionRequestClassifier.PrefersMachineReadableResponse(context))
        {
            await PermissionAuthorizationResponseWriter.WriteFailureAsync(context, decision).ConfigureAwait(false);
            return;
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult).ConfigureAwait(false);
    }
}
