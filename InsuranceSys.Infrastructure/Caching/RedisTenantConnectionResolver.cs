using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using static InsuranceSys.Infrastructure.Caching.RedisConstants;

namespace InsuranceSys.Infrastructure.Caching;

/// <summary>Validates distributed routes against a fresh Master projection on every resolution.</summary>
internal sealed class RedisTenantConnectionResolver(
    ITenantConnectionCache cache,
    MasterDbContext master,
    IConfiguration configuration,
    ILogger<TenantConnectionResolver> logger,
    IHttpContextAccessor accessor) : TenantConnectionResolver(cache, master, configuration, logger)
{
    private readonly RedisTenantConnectionCache _routes = (RedisTenantConnectionCache)cache;

    #region Public Methods
    /// <inheritdoc />
    public override async Task<string> GetConnectionStringAsync(int agencyId)
    {
        var result = await ResolveAsync(agencyId, false).ConfigureAwait(false);
        return result ?? throw new InvalidOperationException(RoutingUnavailable);
    }

    /// <inheritdoc />
    public override Task<string?> GetVerifiedTenantRoutingIdentityAsync(int agencyId) =>
        ResolveAsync(agencyId, true);
    #endregion

    private async Task<string?> ResolveAsync(int agencyId, bool verifyOnly)
    {
        if (agencyId <= 0)
            return null;

        var cancellationToken = accessor.HttpContext?.RequestAborted ?? CancellationToken.None;
        var observed = await _routes.ObserveAsync(agencyId, cancellationToken).ConfigureAwait(false);
        // Keep all authority and SQL construction outside the cache exception boundary.
        var tenant = await MasterDatabase.AgencyDetails.AsNoTracking()
            .Where(item => item.AgencyId == agencyId && item.IsActive && !item.IsDeleted)
            .Select(item => new { item.DatabaseName, item.DatabaseServer })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (tenant == null || string.IsNullOrWhiteSpace(tenant.DatabaseName))
        {
            if (observed.Connection != null)
                await _routes.RejectAsync(agencyId, observed, cancellationToken).ConfigureAwait(false);
            return null;
        }

        var expected = BuildTenantConnectionString(agencyId, tenant.DatabaseName, tenant.DatabaseServer);
        if (observed.Connection != null && !string.Equals(expected, observed.Connection, StringComparison.Ordinal))
        {
            await _routes.RejectAsync(agencyId, observed, cancellationToken).ConfigureAwait(false);
            return verifyOnly ? null : expected;
        }

        if (verifyOnly)
            return CreateRoutingIdentity(tenant.DatabaseServer, tenant.DatabaseName);

        if (observed.Connection == null)
            await _routes.PublishAsync(agencyId, observed, expected, cancellationToken).ConfigureAwait(false);

        return observed.Connection ?? expected;
    }
}
