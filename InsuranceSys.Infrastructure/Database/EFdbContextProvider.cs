using System.Security.Claims;
using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Database
{
    public class EFdbContextProvider : IEFdbContextProvider
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ITenantConnectionResolver _tenantConnectionResolver;
        private readonly IModel _sharedModel;
        private EfdbContext? _context;
        private string? _connectionString;
        private bool _disposed;

        public EFdbContextProvider(
            IConfiguration configuration,
            IHttpContextAccessor httpContextAccessor,
            ITenantConnectionResolver tenantConnectionResolver,
            IModel sharedModel)
        {
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _tenantConnectionResolver = tenantConnectionResolver;
            _sharedModel = sharedModel;
        }

        /// <summary>
        /// Gets the DbContext - creates it once per request, reuses for subsequent calls.
        /// All tenants share a single pre-compiled EF model to prevent model cache explosion.
        /// </summary>
        public async Task<EfdbContext> GetContextAsync()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(EFdbContextProvider));

            // Reuse existing context if already created in this request
            if (_context != null)
                return _context;

            // Get connection string
            var connectionString = await GetConnectionStringAsync();

            // Create new context (only once per request)
            // KEY: UseModel(_sharedModel) ensures all tenants share the same compiled EF
            // metadata instead of EF Core compiling a new model per unique DbContextOptions instance.
            var optionsBuilder = new DbContextOptionsBuilder<EfdbContext>();
            optionsBuilder.AddInterceptors(new TenantAgencyStampInterceptor(ReadSignedInAgencyId()));
            optionsBuilder.UseSqlServer(
                connectionString,
                sqlOptions =>
                {
                    // Connection resilience
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);

                    sqlOptions.CommandTimeout(30);

                    // Performance optimization
                    sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                });

            // Inject the singleton pre-compiled model — prevents one compiled model per tenant
            optionsBuilder.UseModel(_sharedModel);

            // Disable thread safety checks in production (performance optimization)
#if !DEBUG
            optionsBuilder.EnableThreadSafetyChecks(false);
#endif

#if DEBUG
            optionsBuilder.EnableSensitiveDataLogging();
            optionsBuilder.LogTo(Console.WriteLine, LogLevel.Information);
#endif

            _context = new EfdbContext(optionsBuilder.Options);

            return _context;
        }

        /// <inheritdoc />
        public async Task<EfdbContext> CreateForAgencyAsync(int agencyId, CancellationToken cancellationToken = default)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(EFdbContextProvider));
            if (agencyId <= 0)
                throw new InvalidOperationException("Agency id must be a positive value.");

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

        /// <summary>
        /// Gets the connection string for the current tenant
        /// </summary>
        public async Task<string> GetConnectionStringAsync()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(EFdbContextProvider));

            // Cache connection string to avoid repeated session lookups
            if (_connectionString != null)
                return _connectionString;

            _connectionString = await ResolveTenantConnectionStringAsync();

            if (string.IsNullOrEmpty(_connectionString))
                throw new InvalidOperationException(
                    "Tenant connection string not found. User may not be authenticated or tenant is not assigned.");

            return _connectionString;
        }

        /// <summary>The signed-in AgencyId claim. Missing or non-positive values stay null.</summary>
        private int? ReadSignedInAgencyId()
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirstValue("AgencyId");
            if (int.TryParse(claim, out var agencyId) && agencyId > 0)
                return agencyId;

            return null;
        }

        private async Task<string?> ResolveTenantConnectionStringAsync()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var tenantIdClaim = user?.FindFirst("AgencyId")?.Value;

            if (!string.IsNullOrEmpty(tenantIdClaim) && int.TryParse(tenantIdClaim, out var tenantId))
                return await _tenantConnectionResolver.GetConnectionStringAsync(tenantId);

            return _configuration.GetConnectionString("MasterConnection");
        }

        /// <summary>
        /// Async dispose — avoids blocking the thread pool by using DbContext.DisposeAsync().
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            if (_context != null)
                await _context.DisposeAsync();

            _context = null;
            _connectionString = null;
            _disposed = true;
        }

        /// <summary>
        /// Synchronous fallback dispose — delegates to DisposeAsync to avoid duplication.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _context?.Dispose();
            _context = null;
            _connectionString = null;
            _disposed = true;
        }
    }
}
