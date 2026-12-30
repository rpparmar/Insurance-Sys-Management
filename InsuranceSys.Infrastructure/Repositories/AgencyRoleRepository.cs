using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Infrastructure.Repositories
{
    /// <summary>
    /// Tenant repository for agency-defined roles. Listing stays on AgencyRole_GetAll; writes, status changes, and soft delete use EF Core.
    /// </summary>
    public class AgencyRoleRepository : SharedEFdbContextRepositoryBase, IAgencyRoleService
    {
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;
        private const string RoleNameUniqueIndex = "UX_AgencyRoles_RoleName_NotDeleted";

        private readonly IAdoNetDBContext _dbcontext;
        private readonly ILogger<AgencyRoleRepository> _logger;
        private readonly InsuranceSys.Application.Interface.IPermissionCacheInvalidator _permissionCacheInvalidator;

        /// <summary>
        /// Creates the repository with the shared tenant EF provider, ADO.NET context, and logger.
        /// </summary>
        public AgencyRoleRepository(
            IEFdbContextProvider contextProvider,
            IAdoNetDBContext dbcontext,
            ILogger<AgencyRoleRepository> logger,
            InsuranceSys.Application.Interface.IPermissionCacheInvalidator permissionCacheInvalidator) : base(contextProvider)
        {
            _dbcontext = dbcontext;
            _logger = logger;
            _permissionCacheInvalidator = permissionCacheInvalidator;
        }

        #region Public Methods
        /// <summary>
        /// Executes AgencyRole_GetAll against the current tenant database.
        /// </summary>
        public async Task<DataSet> GetAllAsync(ImmutableDictionary<string, object> paramCollections)
        {
            return await _dbcontext
                .GetDataSetAsync(paramCollections, CommandType.StoredProcedure, "AgencyRole_GetAll")
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Loads one non-deleted role, including inactive roles, without tracking.
        /// </summary>
        public async Task<AgencyRoleEntity?> GetByIdAsync(int roleId)
        {
            if (roleId <= 0)
                return null;

            return await ExecuteReadAsync(async context =>
            {
                return await context.EFAgencyRoles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(role => role.RoleId == roleId && !role.IsDeleted)
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Checks trimmed, case-insensitive uniqueness among non-deleted roles, optionally excluding one id.
        /// </summary>
        public async Task<bool> IsRoleNameAvailableAsync(string roleName, int? excludeRoleId = null)
        {
            var normalized = NormalizeRoleName(roleName);
            if (normalized.Length == 0)
                return true;

            var comparison = normalized.ToLowerInvariant();
            return await ExecuteReadAsync(async context =>
            {
                var query = context.EFAgencyRoles
                    .AsNoTracking()
                    .Where(role => !role.IsDeleted && role.RoleName.ToLower() == comparison);

                if (excludeRoleId is > 0)
                    query = query.Where(role => role.RoleId != excludeRoleId.Value);

                var exists = await query.AnyAsync().ConfigureAwait(false);
                return !exists;
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Inserts a new active role. Duplicate names, including concurrent inserts, return DuplicateName.
        /// </summary>
        public async Task<AgencyRoleSaveResult> CreateAsync(AgencyRoleUpsertDto dto)
        {
            if (dto.ActorUserId <= 0)
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.InvalidRequest);

            var roleName = NormalizeRoleName(dto.RoleName);
            if (roleName.Length == 0)
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.InvalidRequest);

            if (!await IsRoleNameAvailableAsync(roleName).ConfigureAwait(false))
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.DuplicateName);

            return await ExecuteWriteAsync(async context =>
            {
                var entity = new AgencyRoleEntity
                {
                    RoleName = roleName,
                    Description = NormalizeDescription(dto.Description),
                    IsActive = true,
                    IsDeleted = false,
                    CreatedByUserId = dto.ActorUserId,
                    CreatedOn = DateTime.UtcNow,
                    ModifiedByUserId = null,
                    ModifiedOn = null
                };

                await context.EFAgencyRoles.AddAsync(entity).ConfigureAwait(false);

                try
                {
                    await context.SaveChangesAsync().ConfigureAwait(false);
                    return new AgencyRoleSaveResult(AgencyRoleSaveStatus.Success, entity.RoleId);
                }
                catch (DbUpdateException ex) when (IsRoleNameUniqueViolation(ex))
                {
                    context.Entry(entity).State = EntityState.Detached;
                    _logger.LogWarning("Agency role create hit the unique role-name index.");
                    return new AgencyRoleSaveResult(AgencyRoleSaveStatus.DuplicateName);
                }
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates name and description only. Status, delete flag, and creation audit stay unchanged.
        /// </summary>
        public async Task<AgencyRoleSaveResult> UpdateAsync(AgencyRoleUpsertDto dto)
        {
            if (dto.RoleId <= 0 || dto.ActorUserId <= 0)
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.InvalidRequest);

            if (dto.RowVersion is not { Length: InsuranceSys.Domain.Constants.AgencyRoles.RowVersionLength })
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.InvalidRequest);

            var roleName = NormalizeRoleName(dto.RoleName);
            if (roleName.Length == 0)
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.InvalidRequest);

            if (!await IsRoleNameAvailableAsync(roleName, dto.RoleId).ConfigureAwait(false))
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.DuplicateName);

            var updateResult = await ExecuteWriteAsync(async context =>
            {
                var entity = await context.EFAgencyRoles
                    .FirstOrDefaultAsync(role => role.RoleId == dto.RoleId && !role.IsDeleted)
                    .ConfigureAwait(false);

                if (entity == null)
                    return new AgencyRoleSaveResult(AgencyRoleSaveStatus.NotFound);

                context.Entry(entity).Property(role => role.RowVersion).OriginalValue = dto.RowVersion;
                entity.RoleName = roleName;
                entity.Description = NormalizeDescription(dto.Description);
                entity.ModifiedByUserId = dto.ActorUserId;
                entity.ModifiedOn = DateTime.UtcNow;

                try
                {
                    await context.SaveChangesAsync().ConfigureAwait(false);
                    return new AgencyRoleSaveResult(AgencyRoleSaveStatus.Success, entity.RoleId);
                }
                catch (DbUpdateConcurrencyException)
                {
                    _logger.LogWarning("Agency role {RoleId} update was rejected because the row version did not match.", dto.RoleId);
                    return new AgencyRoleSaveResult(AgencyRoleSaveStatus.ConcurrencyConflict);
                }
                catch (DbUpdateException ex) when (IsRoleNameUniqueViolation(ex))
                {
                    _logger.LogWarning("Agency role {RoleId} update hit the unique role-name index.", dto.RoleId);
                    return new AgencyRoleSaveResult(AgencyRoleSaveStatus.DuplicateName);
                }
            }).ConfigureAwait(false);

            if (updateResult.Succeeded)
            {
                await _permissionCacheInvalidator
                    .AfterRoleCommittedAsync(dto.RoleId, dto.RowVersion)
                    .ConfigureAwait(false);
            }

            return updateResult;
        }

        /// <summary>
        /// Sets IsActive only. Role name, description, delete flag, and creation audit stay unchanged.
        /// </summary>
        public async Task<AgencyRoleSaveResult> SetActiveAsync(int roleId, bool isActive, byte[] rowVersion, int actorUserId)
        {
            if (roleId <= 0 || actorUserId <= 0 || !IsValidRowVersion(rowVersion))
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.InvalidRequest);

            var statusResult = await ExecuteWriteAsync(async context =>
            {
                var strategy = context.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false);
                    try
                    {
                        context.ChangeTracker.Clear();
                        var entity = await context.EFAgencyRoles
                            .FromSqlInterpolated($"SELECT * FROM dbo.AgencyRoles WITH (UPDLOCK, HOLDLOCK) WHERE RoleId = {roleId}")
                            .FirstOrDefaultAsync()
                            .ConfigureAwait(false);

                        var blocked = EvaluateLifecycleTarget(entity, rowVersion);
                        if (blocked != null)
                        {
                            await transaction.RollbackAsync().ConfigureAwait(false);
                            return blocked;
                        }

                        if (entity is null)
                        {
                            await transaction.RollbackAsync().ConfigureAwait(false);
                            return new AgencyRoleSaveResult(AgencyRoleSaveStatus.NotFound);
                        }

                        if (entity.IsActive == isActive)
                        {
                            await transaction.RollbackAsync().ConfigureAwait(false);
                            return new AgencyRoleSaveResult(
                                isActive ? AgencyRoleSaveStatus.AlreadyActive : AgencyRoleSaveStatus.AlreadyInactive,
                                entity.RoleId);
                        }

                        context.Entry(entity).Property(role => role.RowVersion).OriginalValue = rowVersion;
                        entity.IsActive = isActive;
                        entity.ModifiedByUserId = actorUserId;
                        entity.ModifiedOn = DateTime.UtcNow;

                        await context.SaveChangesAsync().ConfigureAwait(false);
                        await transaction.CommitAsync().ConfigureAwait(false);
                        return new AgencyRoleSaveResult(AgencyRoleSaveStatus.Success, entity.RoleId);
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning("Agency role {RoleId} status change was rejected because the row version did not match.", roleId);
                        return new AgencyRoleSaveResult(AgencyRoleSaveStatus.ConcurrencyConflict);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogError(ex, "Agency role {RoleId} status change failed and was rolled back.", roleId);
                        throw;
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);

            if (statusResult.Succeeded)
            {
                await _permissionCacheInvalidator
                    .AfterRoleCommittedAsync(roleId, rowVersion)
                    .ConfigureAwait(false);
            }

            return statusResult;
        }

        /// <summary>
        /// Soft-deletes a role by setting IsDeleted and clearing IsActive. The row is not removed.
        /// </summary>
        public async Task<AgencyRoleSaveResult> SoftDeleteAsync(int roleId, byte[] rowVersion, int actorUserId)
        {
            if (roleId <= 0 || actorUserId <= 0 || !IsValidRowVersion(rowVersion))
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.InvalidRequest);

            var deleteResult = await ExecuteWriteAsync(async context =>
            {
                var strategy = context.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false);
                    try
                    {
                        context.ChangeTracker.Clear();
                        var entity = await context.EFAgencyRoles
                            .FromSqlInterpolated($"SELECT * FROM dbo.AgencyRoles WITH (UPDLOCK, HOLDLOCK) WHERE RoleId = {roleId}")
                            .FirstOrDefaultAsync()
                            .ConfigureAwait(false);

                        var blocked = EvaluateLifecycleTarget(entity, rowVersion);
                        if (blocked != null)
                        {
                            await transaction.RollbackAsync().ConfigureAwait(false);
                            return blocked;
                        }

                        if (entity is null)
                        {
                            await transaction.RollbackAsync().ConfigureAwait(false);
                            return new AgencyRoleSaveResult(AgencyRoleSaveStatus.NotFound);
                        }

                        var assignedCount = await context.EFAgencyUserRoles
                            .CountAsync(assignment => assignment.RoleId == roleId)
                            .ConfigureAwait(false);
                        if (assignedCount > 0)
                        {
                            await transaction.RollbackAsync().ConfigureAwait(false);
                            return new AgencyRoleSaveResult(AgencyRoleSaveStatus.HasAssignedEmployees, entity.RoleId, assignedCount);
                        }

                        context.Entry(entity).Property(role => role.RowVersion).OriginalValue = rowVersion;
                        entity.IsDeleted = true;
                        entity.IsActive = false;
                        entity.ModifiedByUserId = actorUserId;
                        entity.ModifiedOn = DateTime.UtcNow;

                        await context.SaveChangesAsync().ConfigureAwait(false);
                        await transaction.CommitAsync().ConfigureAwait(false);
                        return new AgencyRoleSaveResult(AgencyRoleSaveStatus.Success, entity.RoleId);
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning("Agency role {RoleId} delete was rejected because the row version did not match.", roleId);
                        return new AgencyRoleSaveResult(AgencyRoleSaveStatus.ConcurrencyConflict);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogError(ex, "Agency role {RoleId} delete failed and was rolled back.", roleId);
                        throw;
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);

            if (deleteResult.Succeeded)
            {
                await _permissionCacheInvalidator
                    .AfterRoleCommittedAsync(roleId, rowVersion)
                    .ConfigureAwait(false);
            }

            return deleteResult;
        }
        #endregion

        #region Private Helpers
        /// <summary>Trims a role name. Null becomes empty.</summary>
        private static string NormalizeRoleName(string? roleName)
            => roleName?.Trim() ?? string.Empty;

        /// <summary>Trims a description and stores blank text as null. Internal spaces and line breaks stay.</summary>
        private static string? NormalizeDescription(string? description)
        {
            if (string.IsNullOrWhiteSpace(description))
                return null;

            return description.Trim();
        }

        /// <summary>True when the submitted token is a SQL Server rowversion value.</summary>
        private static bool IsValidRowVersion(byte[]? rowVersion)
            => rowVersion is { Length: InsuranceSys.Domain.Constants.AgencyRoles.RowVersionLength };

        /// <summary>
        /// Rejects a missing, deleted, or stale role before a listing lifecycle write.
        /// A matching current token is required even when the role is already in the requested state.
        /// </summary>
        private static AgencyRoleSaveResult? EvaluateLifecycleTarget(AgencyRoleEntity? entity, byte[] rowVersion)
        {
            if (entity == null)
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.NotFound);

            if (entity.IsDeleted)
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.AlreadyDeleted, entity.RoleId);

            if (!entity.RowVersion.AsSpan().SequenceEqual(rowVersion))
                return new AgencyRoleSaveResult(AgencyRoleSaveStatus.ConcurrencyConflict, entity.RoleId);

            return null;
        }

        /// <summary>True when SQL Server rejected the write because of the filtered role-name unique index.</summary>
        private static bool IsRoleNameUniqueViolation(DbUpdateException exception)
        {
            if (exception.InnerException is not SqlException sql)
                return false;

            if (sql.Number is not UniqueIndexViolation and not UniqueConstraintViolation)
                return false;

            return sql.Message.Contains(RoleNameUniqueIndex, StringComparison.OrdinalIgnoreCase)
                || sql.Errors.Cast<SqlError>().Any(error =>
                    error.Message.Contains(RoleNameUniqueIndex, StringComparison.OrdinalIgnoreCase));
        }
        #endregion
    }
}
