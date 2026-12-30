using System.Security.Claims;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using Microsoft.AspNetCore.Http;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>
/// Reads the current authenticated caller from HttpContext.User.
/// Query, form, header, and route employee ids are ignored.
/// </summary>
public sealed class AuthenticatedCallerAccessor : IAuthenticatedCallerAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Creates the accessor with the current HTTP context.
    /// </summary>
    public AuthenticatedCallerAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public AuthenticatedCaller GetCaller()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return AuthenticatedCaller.Unauthenticated();

        var userIds = DistinctPositiveInts(user, ClaimTypes.NameIdentifier);
        var agencyIds = DistinctPositiveInts(user, "AgencyId");
        var roles = DistinctValues(user, ClaimTypes.Role);
        var isAmbiguous = userIds.Count > 1 || agencyIds.Count > 1 || roles.Count > 1;

        return new AuthenticatedCaller
        {
            IsAuthenticated = true,
            IsAmbiguous = isAmbiguous,
            UserId = userIds.Count == 1 ? userIds[0] : null,
            AgencyId = agencyIds.Count == 1 ? agencyIds[0] : null,
            RoleName = roles.Count == 1 ? roles[0] : string.Empty,
            AuthenticationScheme = user.Identity.AuthenticationType ?? string.Empty
        };
    }

    private static List<int> DistinctPositiveInts(ClaimsPrincipal user, string claimType)
    {
        return user.FindAll(claimType)
            .Select(claim => int.TryParse(claim.Value, out var value) && value > 0 ? value : (int?)null)
            .Where(value => value.HasValue)
            .Select(value => value!.Value)
            .Distinct()
            .ToList();
    }

    private static List<string> DistinctValues(ClaimsPrincipal user, string claimType)
    {
        return user.FindAll(claimType)
            .Select(claim => claim.Value?.Trim() ?? string.Empty)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}
