using System.Security.Cryptography;
using System.Text;
using InsuranceSys.Application.Interface;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Database
{
    /// <summary>
    /// Resolves and caches tenant-specific SQL Server connection strings based on the authenticated agency context.
    /// </summary>
    public class TenantConnectionResolver : ITenantConnectionResolver
    {
        private readonly ITenantConnectionCache _cache;
        /// <summary>Scoped Master authority for route verification.</summary>
        protected MasterDbContext MasterDatabase { get; }
        private readonly IConfiguration _configuration;
        private readonly ILogger<TenantConnectionResolver> _logger;
        private const string MasterConnection = "MasterConnection";

        /// <summary>
        /// Initializes a new instance of the <see cref="TenantConnectionResolver"/> class.
        /// </summary>
        /// <param name="cache">The tenant connection cache instance.</param>
        /// <param name="masterDb">The master database context.</param>
        /// <param name="configuration">The application configuration.</param>
        /// <param name="logger">The structured logger instance.</param>
        public TenantConnectionResolver(
            ITenantConnectionCache cache,
            MasterDbContext masterDb,
            IConfiguration configuration,
            ILogger<TenantConnectionResolver> logger)
        {
            _cache = cache;
            MasterDatabase = masterDb;
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// Retrieves the SQL connection string for the specified agency, using in-memory cache if present or resolving in real-time from the master database.
        /// </summary>
        /// <param name="agencyId">The unique identifier of the agency (tenant).</param>
        /// <returns>The resolved connection string pointing to the tenant's database.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the agency is inactive, not found, or master connection string is missing.</exception>
        public virtual async Task<string> GetConnectionStringAsync(int agencyId)
        {
            var cached = await _cache.GetConnectionStringAsync(agencyId);
            if (cached != null)
            {
                //_logger.LogInformation("Connection string for AgencyId {AgencyId} retrieved from cache.", agencyId);
                return cached;
            }

            //_logger.LogInformation("Cache miss for AgencyId {AgencyId}. Resolving connection string in real-time from Master DB.", agencyId);

            var tenant = await MasterDatabase.AgencyDetails
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.AgencyId == agencyId && t.IsActive);

            if (tenant == null)
            {
                _logger.LogWarning("Active agency with ID {AgencyId} not found in Master DB.", agencyId);
                throw new InvalidOperationException($"Active agency with ID {agencyId} not found.");
            }

            var connectionString = BuildTenantConnectionString(agencyId, tenant.DatabaseName, tenant.DatabaseServer);
            await _cache.SetConnectionStringAsync(agencyId, connectionString);

            //_logger.LogInformation("Successfully resolved and cached real-time connection string for AgencyId {AgencyId} (Database: {DatabaseName}).", agencyId, tenant.DatabaseName);

            return connectionString;
        }

        /// <summary>
        /// Evicts the cached connection string for the specified agency.
        /// </summary>
        /// <param name="agencyId">The unique identifier of the agency (tenant) to invalidate.</param>
        public async Task InvalidateAsync(int agencyId)
        {
            _logger.LogInformation("Invalidating connection string cache for AgencyId {AgencyId}.", agencyId);
            await _cache.InvalidateAsync(agencyId);
        }

        /// <summary>
        /// Confirms the Master agency is active and that a cached connection still matches that registration.
        /// </summary>
        public virtual async Task<string?> GetVerifiedTenantRoutingIdentityAsync(int agencyId)
        {
            if (agencyId <= 0)
                return null;

            var tenant = await MasterDatabase.AgencyDetails
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.AgencyId == agencyId && item.IsActive && !item.IsDeleted)
                .ConfigureAwait(false);

            if (tenant == null || string.IsNullOrWhiteSpace(tenant.DatabaseName))
                return null;

            var expected = BuildTenantConnectionString(agencyId, tenant.DatabaseName, tenant.DatabaseServer);
            var cached = await _cache.GetConnectionStringAsync(agencyId).ConfigureAwait(false);
            if (cached != null && !string.Equals(cached, expected, StringComparison.Ordinal))
            {
                await _cache.InvalidateAsync(agencyId).ConfigureAwait(false);
                return null;
            }

            return CreateRoutingIdentity(tenant.DatabaseServer, tenant.DatabaseName);
        }

        /// <summary>Applies the same tenant catalog, server and pool policy for both stores.</summary>
        protected string BuildTenantConnectionString(int agencyId, string databaseName, string? databaseServer)
        {
            var masterConnStr = _configuration.GetConnectionString(MasterConnection)
                ?? throw new InvalidOperationException("MasterConnection not configured.");

            var builder = new SqlConnectionStringBuilder(masterConnStr)
            {
                InitialCatalog = databaseName,
                // Constrain per-tenant pool size to prevent connection explosion across hundreds of tenants.
                // 500 tenants × default 100 max pool = 50,000 physical connections (exceeds SQL Server limits).
                MaxPoolSize = 20,
                MinPoolSize = 1,
                ConnectTimeout = 15,
                // Tag connections by tenant so DBA queries (sys.dm_exec_sessions) can identify them.
                ApplicationName = $"InsureSys_Tenant_{agencyId}"
            };

            if (!string.IsNullOrWhiteSpace(databaseServer))
                builder.DataSource = databaseServer;

            return builder.ConnectionString;
        }

        /// <summary>Computes the existing routing fingerprint for permission binding.</summary>
        protected static string CreateRoutingIdentity(string? databaseServer, string databaseName)
        {
            var material = $"{databaseServer?.Trim() ?? string.Empty}|{databaseName.Trim()}";
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(material));
            return Convert.ToHexString(hash);
        }
    }
}

