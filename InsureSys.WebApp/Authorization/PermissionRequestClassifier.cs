using InsuranceSys.Application.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Chooses an authorization response format from request hints.
/// Hints never grant access.
/// </summary>
public static class PermissionRequestClassifier
{
    /// <summary>
    /// True when the caller should receive a machine-readable status instead of an HTML redirect.
    /// </summary>
    public static bool PrefersMachineReadableResponse(HttpContext httpContext)
    {
        if (UsesBearerScheme(httpContext))
            return true;

        var request = httpContext.Request;
        if (string.Equals(
                request.Headers[PermissionAuthorizationConstants.RequestedWithHeaderName],
                PermissionAuthorizationConstants.XmlHttpRequestValue,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (request.HasFormContentType
            && request.Form.ContainsKey(PermissionAuthorizationConstants.DataTablesDrawKey))
        {
            return true;
        }

        if (request.Query.ContainsKey(PermissionAuthorizationConstants.DataTablesDrawKey))
            return true;

        var accept = request.Headers.Accept.ToString();
        return accept.Contains(PermissionAuthorizationConstants.JsonMediaType, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// True when the current endpoint opted into permission authorization.
    /// </summary>
    public static bool IsPermissionEndpoint(HttpContext httpContext)
    {
        var endpoint = httpContext.GetEndpoint();
        if (endpoint == null)
            return false;

        if (endpoint.Metadata.GetOrderedMetadata<RequirePermissionAttribute>().Count > 0)
            return true;

        return endpoint.Metadata
            .GetOrderedMetadata<IAuthorizeData>()
            .Any(data => PermissionPolicyNames.IsPermissionPolicy(data.Policy));
    }

    private static bool UsesBearerScheme(HttpContext httpContext)
    {
        var endpoint = httpContext.GetEndpoint();
        var authorizeData = endpoint?.Metadata.GetOrderedMetadata<IAuthorizeData>() ?? [];
        if (authorizeData.Any(data =>
                !string.IsNullOrWhiteSpace(data.AuthenticationSchemes)
                && data.AuthenticationSchemes.Contains(
                    JwtBearerDefaults.AuthenticationScheme,
                    StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        var authorization = httpContext.Request.Headers.Authorization.ToString();
        return authorization.StartsWith(
            PermissionAuthorizationConstants.BearerSchemePrefix,
            StringComparison.OrdinalIgnoreCase);
    }
}
