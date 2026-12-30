using InsuranceSys.Application.Interface;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>
/// Reads the AgencyId claim from the current authenticated principal.
/// </summary>
public sealed class SignedInAgencyAccessor : ISignedInAgencyAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Creates the accessor with the current HTTP context.
    /// </summary>
    public SignedInAgencyAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public int? GetAgencyId()
    {
        var claim = _httpContextAccessor.HttpContext?.User?.FindFirstValue("AgencyId");
        if (int.TryParse(claim, out var agencyId) && agencyId > 0)
            return agencyId;

        return null;
    }
}
