using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.Extensions.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Collections.Immutable;
using System.Data;
using System.Security.Cryptography;
using InsuranceSys.Domain.Enums;

namespace InsuranceSys.Infrastructure.Repositories
{
    public class AgencyOnboardingRepository : IAgencyOnboardingService
    {
        private readonly MasterDbContext _masterDb;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AgencyOnboardingRepository> _logger;
        private readonly IHostEnvironment _hostEnvironment;
        private readonly ITenantConnectionResolver _tenantConnectionResolver;
        private readonly IPermissionCacheInvalidator _permissionCacheInvalidator;
        private const string MasterConnection = "MasterConnection";
        private sealed class SqlInstanceInfoDto
        {
            public string? InstanceName { get; init; }
            public string? InstanceDefaultDataPath { get; init; }
        }

        public AgencyOnboardingRepository(
            MasterDbContext masterDb,
            IConfiguration configuration,
            IHostEnvironment hostEnvironment,
            ILogger<AgencyOnboardingRepository> logger,
            ITenantConnectionResolver tenantConnectionResolver,
            IPermissionCacheInvalidator permissionCacheInvalidator)
        {
            _masterDb = masterDb;
            _configuration = configuration;
            _hostEnvironment = hostEnvironment;
            _logger = logger;
            _tenantConnectionResolver = tenantConnectionResolver;
            _permissionCacheInvalidator = permissionCacheInvalidator;
        }



        public async Task<(bool Success, string Message)> OnboardAgencyAsync(OnboardAgencyDto dto, int createdByUserId)
        {
            var trimmedName = dto.AgencyName.Trim();
            if (await IsAgencyNameExistsAsync(trimmedName))
                return (false, "An agency with this name already exists.");

            if (await IsAdminUsernameExistsAsync(dto.AdminUsername))
                return (false, "This username is already in use.");

            var agencyCodeForStorage = string.IsNullOrWhiteSpace(dto.AgencyCode) ? null : dto.AgencyCode.Trim();
            if (agencyCodeForStorage != null && await IsAgencyCodeExistsAsync(agencyCodeForStorage))
                return (false, "Agency code already exists.");

            if (await IsDatabaseNameExistsAsync(dto.DesiredDatabaseName))
                return (false, "Database name already in use.");

            var masterConnStr = _configuration.GetConnectionString(MasterConnection)
                ?? throw new InvalidOperationException("MasterConnection not configured.");
            var serverInstance = new SqlConnectionStringBuilder(masterConnStr).DataSource?.Trim() ?? string.Empty;

            try
            {
                var restoreSuccess = await RestoreAgencyDatabaseAsync(dto.DesiredDatabaseName);

                if (!restoreSuccess)
                {
                    //var fallbackEnabled = _configuration.GetValue<bool>("TenantProvisioning:FallbackToMigrations");
                    //if (fallbackEnabled)
                    //{
                    //    await CreateDatabaseViaMigrationsAsync(dto.DesiredDatabaseName);
                    //}
                    //else
                    //{
                    //    return (false, "Database restore failed and fallback is disabled.");
                    //}
                    return (false, "Database restore failed.");
                }

                var agencyDetails = new AgencyDetailsEntity
                {
                    AgencyCode = agencyCodeForStorage,
                    AgencyName = trimmedName,
                    ContactEmail = dto.ContactEmail,
                    ContactPhone = dto.ContactPhone,
                    DatabaseName = dto.DesiredDatabaseName,
                    DatabaseServer = serverInstance,
                    DatabaseUser = null,
                    EncryptedDatabasePassword = null,
                    IsActive = true,
                    CreatedByUserId = createdByUserId
                };

                _masterDb.AgencyDetails.Add(agencyDetails);
                await _masterDb.SaveChangesAsync();

                var (hash, salt) = PasswordHasher.HashPassword(dto.AdminPassword);
                var agencyUser = new AgencyUsersEntity
                {
                    AgencyId = agencyDetails.AgencyId,
                    Username = dto.AdminUsername,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    Email = dto.ContactEmail,
                    FirstName = string.IsNullOrWhiteSpace(dto.FirstName) ? null : dto.FirstName.Trim(),
                    MiddleName = string.IsNullOrWhiteSpace(dto.MiddleName) ? null : dto.MiddleName.Trim(),
                    LastName = string.IsNullOrWhiteSpace(dto.LastName) ? null : dto.LastName.Trim(),
                    DisplayName = BuildDisplayName(dto.FirstName, dto.MiddleName, dto.LastName),
                    Role = (int)Roles.AgencyAdmin,
                    IsActive = true
                };

                _masterDb.AgencyUsers.Add(agencyUser);
                await _masterDb.SaveChangesAsync();

                return (true, $"Agency '{trimmedName}' onboarded successfully. Database: {dto.DesiredDatabaseName}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to onboard agency {AgencyCode}", agencyCodeForStorage ?? "(no code)");
                return (false, $"Onboarding failed: {ex.Message}");
            }
        }

        public async Task<List<AgencyDetailsDto>> GetAllAgencyAsync()
        {
            return await _masterDb.AgencyDetails
                .AsNoTracking()
                .Select(t => new AgencyDetailsDto
                {
                    AgencyId = t.AgencyId,
                    AgencyCode = t.AgencyCode,
                    AgencyName = t.AgencyName,
                    ContactEmail = t.ContactEmail,
                    ContactPhone = t.ContactPhone,
                    DatabaseName = t.DatabaseName,
                    DatabaseServer = t.DatabaseServer,
                    IsActive = t.IsActive,
                    CreatedAtUtc = t.CreatedAtUtc,
                    CreatedByUsername = t.CreatedByUser != null ? t.CreatedByUser.DisplayName : null
                })
                .OrderByDescending(t => t.CreatedAtUtc)
                .ToListAsync();
        }

        public async Task<DataSet> GetAgencyListGridAsync(ImmutableDictionary<string, object> paramCollections)
        {
            var masterConnStr = _configuration.GetConnectionString(MasterConnection)
                ?? throw new InvalidOperationException("MasterConnection not configured.");

            // Use a dedicated pool for admin/grid operations to avoid competing with tenant connections.
            var adminConnStr = new SqlConnectionStringBuilder(masterConnStr)
            {
                ApplicationName = "InsureSys_AdminOps",
                MaxPoolSize = 10,
                ConnectTimeout = 30
            }.ConnectionString;

            await using var connection = new SqlConnection(adminConnStr);
            await connection.OpenAsync();

            await using var cmd = new SqlCommand("Agencies_GetAll", connection)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };

            foreach (var kv in paramCollections)
                cmd.Parameters.Add(kv.Key, InferSqlDbType(kv.Value)).Value = kv.Value ?? DBNull.Value;

            // Replace synchronous SqlDataAdapter.Fill() with async ExecuteReaderAsync to avoid
            // thread pool starvation under concurrent grid requests.
            var ds = new DataSet();
            await using var reader = await cmd.ExecuteReaderAsync();
            do
            {
                var dt = new DataTable();
                dt.Load(reader); // internally advances to next result set (or closes reader if none)
                ds.Tables.Add(dt);
            }
            while (!reader.IsClosed); // reader closed by Load() when no more result sets remain

            return ds;
        }

        public async Task<AgencyDetailsDto?> GetAgencyByIdAsync(int agencyId)
        {
            // Optimize: select the agency admin user once (SQL typically uses OUTER APPLY),
            // instead of repeating the same correlated subquery 4 times.
            return await
                (from t in _masterDb.AgencyDetails.AsNoTracking()
                 where t.AgencyId == agencyId
                 let admin = _masterDb.AgencyUsers
                     .Where(u => u.AgencyId == t.AgencyId && u.Role == (int)Roles.AgencyAdmin && !u.IsDeleted)
                     .OrderBy(u => u.UserId)
                     .Select(u => new
                     {
                         u.Username,
                         u.FirstName,
                         u.MiddleName,
                         u.LastName
                     })
                     .FirstOrDefault()
                 select new AgencyDetailsDto
                 {
                     AgencyId = t.AgencyId,
                     AgencyCode = t.AgencyCode,
                     AgencyName = t.AgencyName,
                     ContactEmail = t.ContactEmail,
                     ContactPhone = t.ContactPhone,
                     DatabaseName = t.DatabaseName,
                     DatabaseServer = t.DatabaseServer,
                     IsActive = t.IsActive,
                     CreatedAtUtc = t.CreatedAtUtc,
                     CreatedByUsername = t.CreatedByUser != null ? t.CreatedByUser.DisplayName : null,

                     AgencyUsername = admin != null ? admin.Username : null,
                     AgencyFirstName = admin != null ? admin.FirstName : null,
                     AgencyMiddleName = admin != null ? admin.MiddleName : null,
                     AgencyLastName = admin != null ? admin.LastName : null
                 })
                .FirstOrDefaultAsync();
        }

        /// <summary>Returns 1 on success, 0 if not found, -1 duplicate name, -2 duplicate code.</summary>
        public async Task<int> UpdateAgencyDetailsAsync(AgencyDetailsDto dto)
        {
            var _agencyDetail = await _masterDb.AgencyDetails.FindAsync(dto.AgencyId);
            if (_agencyDetail == null)
                return 0;

            // Snapshot persisted agency active flag before mutating tracked entity fields.
            var previousAgencyIsActive = _agencyDetail.IsActive;
            var agencyActiveChanged = previousAgencyIsActive != dto.IsActive;

            var trimmedName = dto.AgencyName.Trim();
            if (await IsAgencyNameExistsAsync(trimmedName, dto.AgencyId))
                return -1;

            var codeForStorage = string.IsNullOrWhiteSpace(dto.AgencyCode) ? null : dto.AgencyCode.Trim();
            if (codeForStorage != null && await IsAgencyCodeExistsAsync(codeForStorage, dto.AgencyId))
                return -2;

            _agencyDetail.AgencyName = trimmedName;
            _agencyDetail.AgencyCode = codeForStorage;
            _agencyDetail.ContactEmail = string.IsNullOrWhiteSpace(dto.ContactEmail) ? null : dto.ContactEmail.Trim();
            _agencyDetail.ContactPhone = string.IsNullOrWhiteSpace(dto.ContactPhone) ? null : dto.ContactPhone.Trim();
            _agencyDetail.IsActive = dto.IsActive;
            _agencyDetail.UpdatedAtUtc = DateTime.UtcNow;

            var agencyUsers = await _masterDb.AgencyUsers
                .Where(u => u.AgencyId == dto.AgencyId && !u.IsDeleted)
                .ToListAsync();

            // Only propagate AgencyUsers.IsActive when AgencyDetails.IsActive actually toggles.            
            if (agencyActiveChanged)
            {
                foreach (var u in agencyUsers)
                {                    
                    u.IsActive = dto.IsActive;                    
                }
            }

            // Additionally (refactor): update the Agency Admin profile names from the same DTO,
            // keeping username update behavior in UpdateAgencyAdminUsernameAsync unchanged.
            var userProfile = agencyUsers
                .Where(u => u.Role == (int)Roles.AgencyAdmin)
                .OrderBy(u => u.UserId)
                .FirstOrDefault();
            if (userProfile != null)
            {
                userProfile.FirstName = string.IsNullOrWhiteSpace(dto.AgencyFirstName) ? null : dto.AgencyFirstName.Trim();
                userProfile.MiddleName = string.IsNullOrWhiteSpace(dto.AgencyMiddleName) ? null : dto.AgencyMiddleName.Trim();
                userProfile.LastName = string.IsNullOrWhiteSpace(dto.AgencyLastName) ? null : dto.AgencyLastName.Trim();
                userProfile.DisplayName = BuildDisplayName(userProfile.FirstName, userProfile.MiddleName, userProfile.LastName);
                userProfile.Email= string.IsNullOrWhiteSpace(dto.ContactEmail) ? null : dto.ContactEmail.Trim();
                userProfile.UpdatedAtUtc = DateTime.UtcNow;
            }

            await _masterDb.SaveChangesAsync();
            if (agencyActiveChanged)
            {
                await _tenantConnectionResolver.InvalidateAsync(dto.AgencyId);
                await _permissionCacheInvalidator.AfterAgencyRoutingCommittedAsync(dto.AgencyId);
            }

            return 1;
        }

        public async Task<bool> DeactivateAgencyAsync(int agencyId)
        {
            var agencyDetail = await _masterDb.AgencyDetails.FindAsync(agencyId);
            if (agencyDetail == null) return false;

            agencyDetail.IsDeleted = true;
            agencyDetail.IsActive = false;
            agencyDetail.UpdatedAtUtc = DateTime.UtcNow;

            // FIX: Removed .AsNoTracking() — mutations on untracked entities are silently
            // ignored by SaveChangesAsync(), so IsActive = false was never persisted.
            var agencyUsers = await _masterDb.AgencyUsers
                .Where(u => u.AgencyId == agencyId && !u.IsDeleted)
                .ToListAsync();
            foreach (var u in agencyUsers)
            {
                u.IsActive = false;
                u.UpdatedAtUtc = DateTime.UtcNow;
            }

            await _masterDb.SaveChangesAsync();

            // FIX: Invalidate the cached connection string so deactivated agencies cannot
            // continue to log in via a stale cache entry (up to 60-min exposure window).
            await _tenantConnectionResolver.InvalidateAsync(agencyId);
            await _permissionCacheInvalidator.AfterAgencyRoutingCommittedAsync(agencyId);

            return true;
        }



        public async Task<bool> IsAgencyCodeExistsAsync(string agencyCode, int? excludeAgencyId = null)
        {
            if (string.IsNullOrWhiteSpace(agencyCode))
                return false;

            var trimmed = agencyCode.Trim();
            return await _masterDb.AgencyDetails.AsNoTracking()
                .Where(t => excludeAgencyId == null || t.AgencyId != excludeAgencyId.Value)
                .AnyAsync(t => t.AgencyCode != null && t.AgencyCode == trimmed);
        }

        public async Task<bool> IsAgencyNameExistsAsync(string agencyName, int? excludeAgencyId = null)
        {
            if (string.IsNullOrWhiteSpace(agencyName))
                return false;

            var trimmed = agencyName.Trim();
            var lower = trimmed.ToLowerInvariant();
            return await _masterDb.AgencyDetails.AsNoTracking()
                .Where(t => excludeAgencyId == null || t.AgencyId != excludeAgencyId.Value)
                .AnyAsync(t => t.AgencyName.ToLower() == lower);
        }

        public async Task<bool> IsAdminUsernameExistsAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            var trimmed = username.Trim();
            return await _masterDb.AgencyUsers
                .AnyAsync(u => u.Username == trimmed);
        }

        public async Task<string?> GetAgencyAdminUsernameAsync(int agencyId)
        {
            return await _masterDb.AgencyUsers
                .AsNoTracking()
                .Where(u => u.AgencyId == agencyId && u.Role == (int)Roles.AgencyAdmin)
                .OrderBy(u => u.UserId)
                .Select(u => u.Username)
                .FirstOrDefaultAsync();
        }

        /// <summary>Returns 1 on success, 0 if agency admin user not found, -1 duplicate username.</summary>
        public async Task<int> UpdateAgencyAdminUsernameAsync(int agencyId, string newUsername)
        {
            if (string.IsNullOrWhiteSpace(newUsername))
                return -1;

            var trimmed = newUsername.Trim();

            var user = await _masterDb.AgencyUsers.AsNoTracking()
                .Where(u => u.AgencyId == agencyId && u.Role == (int)Roles.AgencyAdmin)
                .OrderBy(u => u.UserId)
                .FirstOrDefaultAsync();

            if (user == null)
                return 0;

            if (string.Equals(user.Username, trimmed, StringComparison.Ordinal))
                return 1;

            var exists = await _masterDb.AgencyUsers.AnyAsync(u => u.UserId != user.UserId && u.Username == trimmed);
            if (exists)
                return -1;

            user.Username = trimmed;
            user.UpdatedAtUtc = DateTime.UtcNow;
            await _masterDb.SaveChangesAsync();
            return 1;
        }

        private static string BuildDisplayName(string? firstName, string? middlename, string? lastName)
        {
            var fn = string.IsNullOrWhiteSpace(firstName) ? null : firstName.Trim();
            var mn = string.IsNullOrWhiteSpace(middlename) ? null : middlename.Trim();
            var ln = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim();
            var name = string.Join(' ', new[] { fn, mn, ln }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return name;
        }

        /// <summary>
        /// Infers explicit SqlDbType from the CLR value to prevent SQL plan cache bloat.
        /// Using AddWithValue() without explicit types causes string params to be typed as nvarchar(N)
        /// where N is the actual string length — each length variant creates a separate cached query plan.
        /// </summary>
        private static SqlDbType InferSqlDbType(object? value) => value switch
        {
            int => SqlDbType.Int,
            long => SqlDbType.BigInt,
            string => SqlDbType.NVarChar,
            DateTime => SqlDbType.DateTime2,
            decimal => SqlDbType.Decimal,
            bool => SqlDbType.Bit,
            _ => SqlDbType.NVarChar
        };

        public async Task<bool> IsDatabaseNameExistsAsync(string databaseName)
        {
            return await _masterDb.AgencyDetails
                .AnyAsync(t => t.DatabaseName == databaseName);
        }

        private async Task<SqlInstanceInfoDto?> GetSqlInstanceInfoAsync(SqlConnection appMasterDbConnection)
        {
            await using var cmd = new SqlCommand("Get_SQL_Instance", appMasterDbConnection)
            {
                CommandType = System.Data.CommandType.StoredProcedure,
                CommandTimeout = 60
            };

            await using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            string? instanceName = null;
            string? instanceDefaultDataPath = null;

            try
            {
                var instanceNameOrdinal = reader.GetOrdinal("InstanceName");
                if (!reader.IsDBNull(instanceNameOrdinal))
                    instanceName = reader.GetString(instanceNameOrdinal);
            }
            catch (IndexOutOfRangeException)
            {
                // Column not present - leave null; validation will fail below.
            }

            try
            {
                var pathOrdinal = reader.GetOrdinal("InstanceDefaultDataPath");
                if (!reader.IsDBNull(pathOrdinal))
                    instanceDefaultDataPath = reader.GetString(pathOrdinal);
            }
            catch (IndexOutOfRangeException)
            {
                // Column not present - leave null; validation will fail below.
            }

            return new SqlInstanceInfoDto
            {
                InstanceName = instanceName,
                InstanceDefaultDataPath = instanceDefaultDataPath
            };
        }

        /// <summary>
        /// Resolves the tenant template .bak path for RESTORE.
        /// Development: <c>{ContentRoot}/App_Data/{BackupFileName}</c> (file must exist on app host).
        /// Non-Development: <c>TenantProvisioning:SqlServerBackupPath</c> (full path as seen by SQL Server; override via env <c>TenantProvisioning__SqlServerBackupPath</c>).
        /// </summary>
        private bool ResolveTenantBackupPath(out string sqlServerBakPath)
        {
            sqlServerBakPath = string.Empty;
            

            var backupFileNameRaw = _configuration["TenantProvisioning:BackupFileName"];
            var backupFileName = string.IsNullOrWhiteSpace(backupFileNameRaw)
                ? null
                : Path.GetFileName(backupFileNameRaw.Trim());

            if (_hostEnvironment.IsDevelopment())
            {
                if (string.IsNullOrWhiteSpace(backupFileName))
                {
                    _logger.LogWarning(
                        "TenantProvisioning:BackupFileName is missing or invalid; cannot resolve Development backup path.");
                    return false;
                }

                sqlServerBakPath = Path.Combine(_hostEnvironment.ContentRootPath, "App_Data", backupFileName);                
                if (!File.Exists(sqlServerBakPath))
                {
                    _logger.LogError("Backup file not found.");
                    return false;
                }

                return true;
            }

            var configuredPath = _configuration["TenantProvisioning:SqlServerBackupPath"]?.Trim();
            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                _logger.LogWarning("TenantProvisioning:SqlServerBackupPath is empty; cannot restore.");
                return false;
            }

            sqlServerBakPath = configuredPath;            
            return true;
        }

        private async Task<bool> RestoreAgencyDatabaseAsync(string newDbName)
        {
            try
            {
                if (!ResolveTenantBackupPath(out var sqlServerBakPath))
                    return false;

                var masterConnStr = _configuration.GetConnectionString(MasterConnection)!;

                // 1) Fetch SQL instance default data path from app master DB via stored procedure.
                await using var appMasterConnection = new SqlConnection(masterConnStr);
                await appMasterConnection.OpenAsync();

                SqlInstanceInfoDto? sqlInstance;
                try
                {
                    sqlInstance = await GetSqlInstanceInfoAsync(appMasterConnection);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to execute stored procedure Get_SQL_Instance.");
                    return false;
                }

                var instanceDefaultDataPath = sqlInstance?.InstanceDefaultDataPath?.Trim();
                if (string.IsNullOrWhiteSpace(instanceDefaultDataPath))
                {
                    _logger.LogError(
                        "Stored procedure Get_SQL_Instance returned empty InstanceDefaultDataPath. InstanceName={InstanceName}",
                        sqlInstance?.InstanceName);
                    return false;
                }

                // 2) Restore operations must be executed in master DB context.
                var restoreConnBuilder = new SqlConnectionStringBuilder(masterConnStr)
                {
                    InitialCatalog = "master"
                };

                await using var connection = new SqlConnection(restoreConnBuilder.ConnectionString);
                await connection.OpenAsync();

                var fileListSql = "RESTORE FILELISTONLY FROM DISK = @BakPath";
                string? logicalData = null, logicalLog = null;

                try
                {
                    await using (var cmd = new SqlCommand(fileListSql, connection))
                    {
                        cmd.Parameters.AddWithValue("@BakPath", sqlServerBakPath);
                        await using var reader = await cmd.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            var type = reader["Type"].ToString();
                            var logicalName = reader["LogicalName"].ToString();
                            if (type == "D") logicalData = logicalName;
                            else if (type == "L") logicalLog = logicalName;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, message: ex.Message);
                    return false;
                }

                if (logicalData == null || logicalLog == null)
                {
                    _logger.LogError("Could not read logical file names from backup.");
                    return false;
                }

                var mdfPath = Path.Combine(instanceDefaultDataPath, newDbName + "_Data.mdf");
                var ldfPath = Path.Combine(instanceDefaultDataPath, newDbName + "_Log.ldf");

                _logger.LogInformation(
                    "Restoring agency DB {DbName} using instance default path {InstancePath}. MDF={MdfPath} LDF={LdfPath}",
                    newDbName,
                    instanceDefaultDataPath,
                    mdfPath,
                    ldfPath);

                var restoreSql = $@"
                RESTORE DATABASE [{newDbName}]
                FROM DISK = @BakPath
                WITH 
                    MOVE @LogicalData TO @MdfPath,
                    MOVE @LogicalLog  TO @LdfPath,
                    REPLACE, STATS = 10;";

                await using (var cmd = new SqlCommand(restoreSql, connection))
                {
                    cmd.CommandTimeout = 300;
                    cmd.Parameters.AddWithValue("@BakPath", sqlServerBakPath);
                    cmd.Parameters.AddWithValue("@LogicalData", logicalData);
                    cmd.Parameters.AddWithValue("@MdfPath", mdfPath);
                    cmd.Parameters.AddWithValue("@LogicalLog", logicalLog);
                    cmd.Parameters.AddWithValue("@LdfPath", ldfPath);
                    await cmd.ExecuteNonQueryAsync();
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, message: ex.Message);
                return false;
            }
        }

        //private async Task CreateDatabaseViaMigrationsAsync(string dbName)
        //{
        //    var masterConnStr = _configuration.GetConnectionString(MasterConnection)!;
        //    var builder = new SqlConnectionStringBuilder(masterConnStr)
        //    {
        //        InitialCatalog = dbName
        //    };

        //    var optionsBuilder = new DbContextOptionsBuilder<EfdbContext>();
        //    optionsBuilder.UseSqlServer(builder.ConnectionString, sql =>
        //    {
        //        sql.EnableRetryOnFailure(3);
        //        sql.CommandTimeout(120);
        //    });

        //    await using var tenantContext = new EfdbContext(optionsBuilder.Options);
        //    await tenantContext.Database.MigrateAsync();

        //    _logger.LogInformation("Agency DB {DbName} created via EF migrations (fallback).", dbName);
        //}


    }
}
