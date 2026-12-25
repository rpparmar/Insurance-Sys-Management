using InsuranceSys.Application.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace InsuranceSys.Infrastructure.Database;

/// <summary>
/// Builds a short-lived tenant context from an explicit agency id.
/// Request-time resolution through <see cref="EFdbContextProvider"/> is unchanged.
/// </summary>
public sealed class TenantEfdbContextFactory
{
    private readonly ITenantConnectionResolver _tenantConnectionResolver;
    private readonly IModel _sharedModel;

    /// <summary>Creates the factory.</summary>
    public TenantEfdbContextFactory(ITenantConnectionResolver tenantConnectionResolver, IModel sharedModel)
    {
        _tenantConnectionResolver = tenantConnectionResolver;
        _sharedModel = sharedModel;
    }

    /// <summary>
    /// Opens a context for <paramref name="agencyId"/>. The caller disposes it.
    /// </summary>
    public async Task<EfdbContext> CreateAsync(int agencyId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connectionString = await _tenantConnectionResolver.GetConnectionStringAsync(agencyId).ConfigureAwait(false);
        var optionsBuilder = new DbContextOptionsBuilder<EfdbContext>();
        optionsBuilder.AddInterceptors(new TenantAgencyStampInterceptor(agencyId));
        optionsBuilder.UseSqlServer(
            connectionString,
            sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
                sqlOptions.CommandTimeout(30);
                sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            });
        optionsBuilder.UseModel(_sharedModel);
        return new EfdbContext(optionsBuilder.Options);
    }
}
