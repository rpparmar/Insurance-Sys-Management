using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Infrastructure.Repositories
{
    public sealed class SubUsersRepository : ISubUsersService
    {
        private readonly MasterDbContext _masterDb;
        private readonly IConfiguration _configuration;
        private const string MasterConnection = "MasterConnection";

        public SubUsersRepository(MasterDbContext masterDb, IConfiguration configuration)
        {
            _masterDb = masterDb;
            _configuration = configuration;
        }

        public async Task<DataSet> GetSubUsersGridAsync(ImmutableDictionary<string, object> paramCollections)
        {
            var masterConnStr = _configuration.GetConnectionString(MasterConnection)
                ?? throw new InvalidOperationException("MasterConnection not configured.");

            // Dedicated pool for admin/grid operations to avoid exhausting tenant connection pools.
            var adminConnStr = new SqlConnectionStringBuilder(masterConnStr)
            {
                ApplicationName = "InsureSys_AdminOps",
                MaxPoolSize = 10,
                ConnectTimeout = 30
            }.ConnectionString;

            await using var connection = new SqlConnection(adminConnStr);
            await connection.OpenAsync();

            await using var cmd = new SqlCommand("SubUsers_GetAll_By_AgencyId", connection)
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

        public async Task<AgencyUsersEntity?> GetSubUserByIdAsync(int userId, int agencyId)
        {
            return await _masterDb.AgencyUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.UserId == userId
                    && u.AgencyId == agencyId
                    && !u.IsDeleted
                    && u.IsSubUser);
        }

        /// <summary>
        /// Active Agent sub users of one agency. Each value is the mapped AgencyUsers.UserId.
        /// Password hash and salt are not read. An inactive or deleted current Agent mapping is included once.
        /// </summary>
        public async Task<IReadOnlyList<SubUserOptionDto>> GetActiveSubUsersAsync(int agencyId, int? currentUserId = null)
        {
            var activeRows = await _masterDb.AgencyUsers
                .AsNoTracking()
                .Where(agencyUser =>
                    agencyUser.AgencyId == agencyId
                    && agencyUser.IsSubUser
                    && agencyUser.Role == (int)Roles.Agent
                    && !agencyUser.IsDeleted
                    && agencyUser.IsActive)
                .Select(agencyUser => new
                {
                    agencyUser.UserId,
                    agencyUser.FirstName,
                    agencyUser.LastName,
                    agencyUser.DisplayName,
                    agencyUser.Username
                })
                .ToListAsync()
                .ConfigureAwait(false);

            var options = activeRows
                .Select(row => new SubUserOptionDto
                {
                    UserId = row.UserId,
                    DisplayName = BuildSubUserLabel(row.FirstName, row.LastName, row.DisplayName, row.Username)
                })
                .ToList();

            if (currentUserId is int mappedUserId
                && mappedUserId > 0
                && options.All(option => option.UserId != mappedUserId))
            {
                var current = await _masterDb.AgencyUsers
                    .AsNoTracking()
                    .Where(agencyUser =>
                        agencyUser.UserId == mappedUserId
                        && agencyUser.AgencyId == agencyId
                        && agencyUser.IsSubUser
                        && agencyUser.Role == (int)Roles.Agent
                        && (!agencyUser.IsActive || agencyUser.IsDeleted))
                    .Select(agencyUser => new
                    {
                        agencyUser.UserId,
                        agencyUser.FirstName,
                        agencyUser.LastName,
                        agencyUser.DisplayName,
                        agencyUser.Username
                    })
                    .FirstOrDefaultAsync()
                    .ConfigureAwait(false);

                if (current != null)
                {
                    options.Add(new SubUserOptionDto
                    {
                        UserId = current.UserId,
                        DisplayName = BuildSubUserLabel(current.FirstName, current.LastName, current.DisplayName, current.Username)
                            + Constants.SubUserMapping.InactiveLabelSuffix
                    });
                }
            }

            options.Sort(CompareSubUserOptions);
            return options;
        }

        public async Task<(bool Success, string Message, int? UserId)> CreateSubUserAsync(SubUserUpsertDto dto, int agencyId)
        {
            var username = (dto.UserName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(username))
                return (false, "Username is required.", null);

            if (dto.Role < (int)Roles.Agent)
                return (false, "Invalid role selection.", null);

            if (await IsUsernameExistsAsync(username, null))
                return (false, "This username is already in use.", null);

            if (string.IsNullOrWhiteSpace(dto.Password))
                return (false, "Password is required.", null);

            var (hash, salt) = PasswordHasher.HashPassword(dto.Password);

            var entity = new AgencyUsersEntity
            {
                AgencyId = agencyId,
                Username = username,
                PasswordHash = hash,
                PasswordSalt = salt,
                Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                FirstName = string.IsNullOrWhiteSpace(dto.FirstName) ? null : dto.FirstName.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(dto.MiddleName) ? null : dto.MiddleName.Trim(),
                LastName = string.IsNullOrWhiteSpace(dto.LastName) ? null : dto.LastName.Trim(),
                DisplayName = BuildDisplayName(dto.FirstName, dto.MiddleName, dto.LastName),
                Role = dto.Role,
                IsActive = dto.IsActive,
                IsDeleted = false,
                IsSubUser = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            _masterDb.AgencyUsers.Add(entity);
            await _masterDb.SaveChangesAsync();
            return (true, "User created successfully.", entity.UserId);
        }

        public async Task<(bool Success, string Message)> UpdateSubUserAsync(SubUserUpsertDto dto, int agencyId)
        {
            var username = (dto.UserName ?? string.Empty).Trim();
            if (dto.UserId <= 0)
                return (false, "Invalid user.");
            if (string.IsNullOrWhiteSpace(username))
                return (false, "Username is required.");
            if (dto.Role < (int)Roles.Agent)
                return (false, "Invalid role selection.");

            var entity = await _masterDb.AgencyUsers
                .FirstOrDefaultAsync(u =>
                    u.UserId == dto.UserId
                    && u.AgencyId == agencyId
                    && !u.IsDeleted
                    && u.IsSubUser);

            if (entity == null)
                return (false, "User not found.");

            if (!string.Equals(entity.Username, username, StringComparison.Ordinal)
                && await IsUsernameExistsAsync(username, dto.UserId))
            {
                return (false, "This username is already in use.");
            }

            entity.Username = username;
            entity.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();
            entity.FirstName = string.IsNullOrWhiteSpace(dto.FirstName) ? null : dto.FirstName.Trim();
            entity.MiddleName = string.IsNullOrWhiteSpace(dto.MiddleName) ? null : dto.MiddleName.Trim();
            entity.LastName = string.IsNullOrWhiteSpace(dto.LastName) ? null : dto.LastName.Trim();
            entity.DisplayName = BuildDisplayName(dto.FirstName, dto.MiddleName, dto.LastName);
            entity.Role = dto.Role;
            entity.IsActive = dto.IsActive;
            entity.IsSubUser = true;
            entity.UpdatedAtUtc = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(dto.Password))
            {
                var (hash, salt) = PasswordHasher.HashPassword(dto.Password);
                entity.PasswordHash = hash;
                entity.PasswordSalt = salt;
            }

            await _masterDb.SaveChangesAsync();
            return (true, "User updated successfully.");
        }

        public async Task<bool> SoftDeleteSubUserAsync(int userId, int agencyId)
        {
            var entity = await _masterDb.AgencyUsers
                .FirstOrDefaultAsync(u =>
                    u.UserId == userId
                    && u.AgencyId == agencyId
                    && !u.IsDeleted
                    && u.IsSubUser);

            if (entity == null)
                return false;

            entity.IsDeleted = true;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            await _masterDb.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetSubUserActiveAsync(int userId, int agencyId, bool isActive)
        {
            var entity = await _masterDb.AgencyUsers
                .FirstOrDefaultAsync(u =>
                    u.UserId == userId
                    && u.AgencyId == agencyId
                    && !u.IsDeleted
                    && u.IsSubUser);

            if (entity == null)
                return false;

            entity.IsActive = isActive;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            await _masterDb.SaveChangesAsync();
            return true;
        }

        public async Task<bool> IsUsernameExistsAsync(string username, int? excludeUserId = null)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            var trimmed = username.Trim();
            return await _masterDb.AgencyUsers
                .AnyAsync(u => (excludeUserId == null || u.UserId != excludeUserId.Value) && u.Username == trimmed);
        }

        /// <summary>
        /// Loads one agency membership row without password hash or salt.
        /// </summary>
        public async Task<AssignableEmployeeDto?> GetEmployeeMembershipAsync(int userId, int agencyId)
        {
            if (userId <= 0 || agencyId <= 0)
                return null;

            var rows = await GetEmployeeMembershipsAsync([userId], agencyId).ConfigureAwait(false);
            return rows.Count == 0 ? null : rows[0];
        }

        /// <summary>
        /// Loads membership rows for the supplied ids in this agency, including deleted employees.
        /// </summary>
        public async Task<IReadOnlyList<AssignableEmployeeDto>> GetEmployeeMembershipsAsync(IReadOnlyCollection<int> userIds, int agencyId)
        {
            if (userIds == null || userIds.Count == 0 || agencyId <= 0)
                return [];

            var distinctIds = userIds.Where(id => id > 0).Distinct().ToArray();
            if (distinctIds.Length == 0)
                return [];

            var rows = await _masterDb.AgencyUsers
                .AsNoTracking()
                .Where(agencyUser => distinctIds.Contains(agencyUser.UserId) && agencyUser.AgencyId == agencyId)
                .Select(agencyUser => new
                {
                    agencyUser.UserId,
                    agencyUser.AgencyId,
                    agencyUser.Role,
                    agencyUser.IsSubUser,
                    agencyUser.IsActive,
                    agencyUser.IsDeleted,
                    agencyUser.Username,
                    agencyUser.FirstName,
                    agencyUser.LastName,
                    agencyUser.DisplayName
                })
                .ToListAsync()
                .ConfigureAwait(false);

            return rows
                .Select(row => new AssignableEmployeeDto
                {
                    UserId = row.UserId,
                    AgencyId = row.AgencyId,
                    Role = row.Role,
                    IsSubUser = row.IsSubUser,
                    IsActive = row.IsActive,
                    IsDeleted = row.IsDeleted,
                    Username = row.Username,
                    DisplayName = BuildSubUserLabel(row.FirstName, row.LastName, row.DisplayName, row.Username)
                })
                .ToList();
        }

        /// <summary>
        /// First and last name when either is present, otherwise the display name, otherwise the username.
        /// </summary>
        private static string BuildSubUserLabel(string? firstName, string? lastName, string? displayName, string? username)
        {
            var first = string.IsNullOrWhiteSpace(firstName) ? null : firstName.Trim();
            var last = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim();
            if (first != null || last != null)
            {
                var parts = new List<string>(2);
                if (first != null)
                    parts.Add(first);
                if (last != null)
                    parts.Add(last);
                return string.Join(' ', parts);
            }

            if (!string.IsNullOrWhiteSpace(displayName))
                return displayName.Trim();

            return (username ?? string.Empty).Trim();
        }

        private static int CompareSubUserOptions(SubUserOptionDto left, SubUserOptionDto right)
        {
            var byLabel = string.Compare(left.DisplayName, right.DisplayName, StringComparison.OrdinalIgnoreCase);
            return byLabel != 0 ? byLabel : left.UserId.CompareTo(right.UserId);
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
    }
}

