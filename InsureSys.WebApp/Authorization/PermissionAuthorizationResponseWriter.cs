using System.Text.Json;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.DTO;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Writes safe authorization failure responses for opted-in permission endpoints.
/// </summary>
public static class PermissionAuthorizationResponseWriter
{
    /// <summary>
    /// Writes 401, 403, or 503 and prevents shared caching of the response.
    /// </summary>
    public static async Task WriteFailureAsync(HttpContext httpContext, PermissionDecision? decision)
    {
        var outcome = decision?.Outcome ?? PermissionDecisionOutcome.Denied;
        var (statusCode, outcomeName, message) = outcome switch
        {
            PermissionDecisionOutcome.Unauthenticated => (
                StatusCodes.Status401Unauthorized,
                PermissionAuthorizationConstants.UnauthenticatedOutcome,
                PermissionAuthorizationMessages.Unauthenticated),
            PermissionDecisionOutcome.Unavailable => (
                StatusCodes.Status503ServiceUnavailable,
                PermissionAuthorizationConstants.UnavailableOutcome,
                PermissionAuthorizationMessages.Unavailable),
            _ => (
                StatusCodes.Status403Forbidden,
                PermissionAuthorizationConstants.ForbiddenOutcome,
                PermissionAuthorizationMessages.Forbidden)
        };

        if (!httpContext.User.Identity?.IsAuthenticated ?? true)
        {
            statusCode = StatusCodes.Status401Unauthorized;
            outcomeName = PermissionAuthorizationConstants.UnauthenticatedOutcome;
            message = PermissionAuthorizationMessages.Unauthenticated;
        }

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.Headers.CacheControl = "no-store";
        httpContext.Response.ContentType = PermissionAuthorizationConstants.JsonMediaType;

        var payload = new Dictionary<string, string>
        {
            [PermissionAuthorizationConstants.OutcomePropertyName] = outcomeName,
            [PermissionAuthorizationConstants.MessagePropertyName] = message
        };
        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(payload)).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads the last stored permission decision for the current request.
    /// </summary>
    public static PermissionDecision? GetStoredDecision(HttpContext httpContext) =>
        httpContext.Items.TryGetValue(PermissionAuthorizationConstants.DecisionItemKey, out var value)
            ? value as PermissionDecision
            : null;
}
