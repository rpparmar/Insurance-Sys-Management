using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Repositories
{
    /// <summary>
    /// Tenant repository for employee agency-role assignments. Mapping writes and audit rows share one transaction.
    /// </summary>
    public class AgencyUserRoleRepository : SharedEFdbContextRepositoryBase, IAgencyUserRoleService
    {
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;

        private readonly ILogger<AgencyUserRoleRepository> _logger;

        /// <summary>
        /// Creates the repository with the shared tenant EF provider and logger.
        /// </summary>
        public AgencyUserRoleRepository(
            IEFdbContextProvider contextProvider,
            ILogger<AgencyUserRoleRepository> logger) : base(contextProvider)
        {
            _logger = logger;
        }

        #region Public Methods
        /// <summary>
        /// Loads active, non-deleted roles ordered by name.
        /// </summary>
        public async Task<IReadOnlyList<AgencyRoleLookupDto>> GetAvailableRolesAsync()
        {
            return await ExecuteReadAsync(async context =>
            {
                return await context.EFAgencyRoles
                    .AsNoTracking()
                    .Where(role => role.IsActive && !role.IsDeleted)
                    .OrderBy(role => role.RoleName)
                    .ThenBy(role => role.RoleId)
                    .Select(role => new AgencyRoleLookupDto
                    {
                        RoleId = role.RoleId,
                        RoleName = role.RoleName,
                        IsActive = role.IsActive
                    })
                    .ToListAsync()
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Loads one current assignment and the assigned role name and status.
        /// A missing role row is returned so the preview can report an inconsistent mapping.
        /// </summary>
        public async Task<AgencyUserRoleDto?> GetAssignedRoleAsync(int userId)
        {
            if (userId <= 0)
                return null;

            return await ExecuteReadAsync(async context =>
            {
                var row = await (
                    from assignment in context.EFAgencyUserRoles.AsNoTracking()
                    join role in context.EFAgencyRoles.AsNoTracking() on assignment.RoleId equals role.RoleId into roles
                    from role in roles.DefaultIfEmpty()
                    where assignment.UserId == userId
                    select new AgencyUserRoleDto
                    {
                        UserId = assignment.UserId,
                        RoleId = assignment.RoleId,
                        RoleName = role != null ? role.RoleName : string.Empty,
                        RoleIsActive = role != null && role.IsActive,
                        RoleIsDeleted = role != null && role.IsDeleted,
                        RoleIsMissing = role == null,
                        RowVersion = assignment.RowVersion,
                        OverrideRevision = assignment.OverrideRevision,
                        RoleRowVersion = role != null ? role.RowVersion : Array.Empty<byte>()
                    })
                    .FirstOrDefaultAsync()
                    .ConfigureAwait(false);

                if (row is { RoleIsMissing: true })
                {
                    _logger.LogWarning(
                        "Employee {UserId} is mapped to missing agency role {RoleId}.",
                        row.UserId,
                        row.RoleId);
                }
                else if (row is { RoleIsDeleted: true })
                {
                    _logger.LogWarning(
                        "Employee {UserId} is mapped to deleted agency role {RoleId}.",
                        row.UserId,
                        row.RoleId);
                }

                return row;
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Loads assignments for the supplied employee ids in one projected query.
        /// </summary>
        public async Task<IReadOnlyList<AgencyUserRoleDto>> GetAssignedRolesByUserIdsAsync(IReadOnlyCollection<int> userIds)
        {
            if (userIds == null || userIds.Count == 0)
                return [];

            var distinctIds = userIds.Where(id => id > 0).Distinct().ToArray();
            if (distinctIds.Length == 0)
                return [];

            return await ExecuteReadAsync(async context =>
            {
                return await (
                    from assignment in context.EFAgencyUserRoles.AsNoTracking()
                    join role in context.EFAgencyRoles.AsNoTracking() on assignment.RoleId equals role.RoleId
                    where distinctIds.Contains(assignment.UserId)
                    select new AgencyUserRoleDto
                    {
                        UserId = assignment.UserId,
                        RoleId = assignment.RoleId,
                        RoleName = role.RoleName,
                        RoleIsActive = role.IsActive,
                        RoleIsDeleted = role.IsDeleted,
                        RowVersion = assignment.RowVersion,
                        OverrideRevision = assignment.OverrideRevision,
                        RoleRowVersion = role.RowVersion
                    })
                    .ToListAsync()
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Inserts or replaces a mapping after locking the target role and checking the original token.
        /// </summary>
        public async Task<AgencyUserRoleAssignmentResult> AssignRoleAsync(AgencyUserRoleAssignmentDto dto)
        {
            if (dto.UserId <= 0 || dto.RoleId <= 0 || dto.ActorUserId <= 0)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRequest, dto.UserId);

            return await ExecuteWriteAsync(async context =>
            {
                var strategy = context.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false);
                    try
                    {
                        context.ChangeTracker.Clear();
                        var result = await PersistAssignmentAsync(context, dto).ConfigureAwait(false);
                        if (result.Succeeded)
                            await transaction.CommitAsync().ConfigureAwait(false);
                        else
                            await transaction.RollbackAsync().ConfigureAwait(false);

                        return result;
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning("Employee {UserId} role assignment was rejected because the mapping token did not match.", dto.UserId);
                        return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, dto.UserId);
                    }
                    catch (DbUpdateException ex) when (IsDuplicateUserAssignment(ex))
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning("Employee {UserId} already has a role assignment.", dto.UserId);
                        return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, dto.UserId);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogError(ex, "Employee {UserId} role assignment failed and was rolled back.", dto.UserId);
                        return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.PersistenceFailure, dto.UserId);
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes the current mapping when the original assigned state and token still match.
        /// </summary>
        public async Task<AgencyUserRoleAssignmentResult> RemoveRoleAsync(
            int userId,
            int actorUserId,
            byte[]? originalRowVersion,
            bool originallyAssigned,
            string? removalReason = null)
        {
            if (userId <= 0 || actorUserId <= 0)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRequest, userId);

            if (!originallyAssigned)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.Unchanged, userId);

            if (!IsValidRowVersion(originalRowVersion))
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRequest, userId);

            return await ExecuteWriteAsync(async context =>
            {
                var strategy = context.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false);
                    try
                    {
                        context.ChangeTracker.Clear();
                        var result = await PersistRemovalAsync(
                            context,
                            userId,
                            actorUserId,
                            originalRowVersion!,
                            removalReason).ConfigureAwait(false);
                        if (result.Succeeded)
                            await transaction.CommitAsync().ConfigureAwait(false);
                        else
                            await transaction.RollbackAsync().ConfigureAwait(false);

                        return result;
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning("Employee {UserId} role removal was rejected because the mapping token did not match.", userId);
                        return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, userId);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogError(ex, "Employee {UserId} role removal failed and was rolled back.", userId);
                        return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.PersistenceFailure, userId);
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// True when the role still has at least one current mapping.
        /// </summary>
        public async Task<bool> HasAssignedEmployeesAsync(int roleId)
        {
            return await CountAssignedEmployeesAsync(roleId).ConfigureAwait(false) > 0;
        }

        /// <summary>
        /// Counts current mappings for one role.
        /// </summary>
        public async Task<int> CountAssignedEmployeesAsync(int roleId)
        {
            if (roleId <= 0)
                return 0;

            return await ExecuteReadAsync(async context =>
            {
                return await context.EFAgencyUserRoles
                    .AsNoTracking()
                    .CountAsync(assignment => assignment.RoleId == roleId)
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Counts current mappings for the supplied roles in one grouped query.
        /// </summary>
        public async Task<IReadOnlyDictionary<int, int>> GetAssignedCountsByRoleIdsAsync(IReadOnlyCollection<int> roleIds)
        {
            if (roleIds == null || roleIds.Count == 0)
                return new Dictionary<int, int>();

            var distinctIds = roleIds.Where(id => id > 0).Distinct().ToArray();
            if (distinctIds.Length == 0)
                return new Dictionary<int, int>();

            return await ExecuteReadAsync(async context =>
            {
                var rows = await context.EFAgencyUserRoles
                    .AsNoTracking()
                    .Where(assignment => distinctIds.Contains(assignment.RoleId))
                    .GroupBy(assignment => assignment.RoleId)
                    .Select(group => new { RoleId = group.Key, Count = group.Count() })
                    .ToListAsync()
                    .ConfigureAwait(false);

                return (IReadOnlyDictionary<int, int>)rows.ToDictionary(row => row.RoleId, row => row.Count);
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Returns employee ids currently mapped to the role.
        /// </summary>
        public async Task<IReadOnlyList<int>> GetAssignedUserIdsAsync(int roleId)
        {
            if (roleId <= 0)
                return [];

            return await ExecuteReadAsync(async context =>
            {
                return await context.EFAgencyUserRoles
                    .AsNoTracking()
                    .Where(assignment => assignment.RoleId == roleId)
                    .Select(assignment => assignment.UserId)
                    .ToListAsync()
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Writes an initial assignment or a replacement after locking the involved roles.
        /// </summary>
        private async Task<AgencyUserRoleAssignmentResult> PersistAssignmentAsync(
            EfdbContext context,
            AgencyUserRoleAssignmentDto dto)
        {
            var existing = await context.EFAgencyUserRoles
                .FirstOrDefaultAsync(assignment => assignment.UserId == dto.UserId)
                .ConfigureAwait(false);

            if (existing == null)
            {
                if (dto.OriginallyAssigned)
                    return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, dto.UserId);

                var role = await LockAssignableRoleAsync(context, dto.RoleId).ConfigureAwait(false);
                if (role == null)
                    return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRole, dto.UserId);

                var now = DateTime.UtcNow;
                var entity = new AgencyUserRoleEntity
                {
                    UserId = dto.UserId,
                    RoleId = dto.RoleId,
                    AssignedByUserId = dto.ActorUserId,
                    AssignedOn = now,
                    ModifiedByUserId = null,
                    ModifiedOn = null
                };

                await context.EFAgencyUserRoles.AddAsync(entity).ConfigureAwait(false);
                await context.EFAgencyPermissionAuditLogs.AddAsync(BuildAudit(
                    Constants.AgencyUserRoles.ActionRoleAssigned,
                    dto.RoleId,
                    dto.UserId,
                    dto.ActorUserId,
                    now,
                    Constants.AgencyUserRoles.UnassignedSnapshot,
                    FormatRoleSnapshot(role.RoleId, role.RoleName))).ConfigureAwait(false);

                await context.SaveChangesAsync().ConfigureAwait(false);
                return new AgencyUserRoleAssignmentResult(
                    AgencyUserRoleAssignmentStatus.Assigned,
                    dto.UserId,
                    role.RoleId,
                    role.RoleName,
                    entity.RowVersion);
            }

            if (!dto.OriginallyAssigned || !IsValidRowVersion(dto.OriginalRowVersion))
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, dto.UserId);

            if (!existing.RowVersion.AsSpan().SequenceEqual(dto.OriginalRowVersion))
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, dto.UserId);

            if (dto.OriginalOverrideRevision is long expectedRevision && existing.OverrideRevision != expectedRevision)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, dto.UserId);

            if (existing.RoleId == dto.RoleId)
            {
                var currentRole = await context.EFAgencyRoles
                    .AsNoTracking()
                    .FirstOrDefaultAsync(role => role.RoleId == existing.RoleId)
                    .ConfigureAwait(false);

                return new AgencyUserRoleAssignmentResult(
                    AgencyUserRoleAssignmentStatus.Unchanged,
                    dto.UserId,
                    existing.RoleId,
                    currentRole?.RoleName,
                    existing.RowVersion);
            }

            var firstRoleId = Math.Min(existing.RoleId, dto.RoleId);
            var secondRoleId = Math.Max(existing.RoleId, dto.RoleId);
            var firstRole = await LockRoleAsync(context, firstRoleId).ConfigureAwait(false);
            AgencyRoleEntity? secondRole = firstRoleId == secondRoleId
                ? firstRole
                : await LockRoleAsync(context, secondRoleId).ConfigureAwait(false);

            var previousRole = existing.RoleId == firstRoleId ? firstRole : secondRole;
            var nextRole = dto.RoleId == firstRoleId ? firstRole : secondRole;

            if (nextRole == null || !nextRole.IsActive || nextRole.IsDeleted)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.InvalidRole, dto.UserId);

            var originalRowVersion = dto.OriginalRowVersion!;
            context.Entry(existing).Property(assignment => assignment.RowVersion).OriginalValue = originalRowVersion;
            existing.RoleId = dto.RoleId;
            existing.ModifiedByUserId = dto.ActorUserId;
            existing.ModifiedOn = DateTime.UtcNow;

            var changeSetId = Guid.NewGuid();
            await ApplyOverrideLifecycleAsync(context, dto, existing, changeSetId, existing.ModifiedOn.Value).ConfigureAwait(false);

            await context.EFAgencyPermissionAuditLogs.AddAsync(BuildAudit(
                Constants.AgencyUserRoles.ActionRoleReassigned,
                dto.RoleId,
                dto.UserId,
                dto.ActorUserId,
                existing.ModifiedOn.Value,
                FormatRoleSnapshot(previousRole?.RoleId ?? existing.RoleId, previousRole?.RoleName),
                FormatRoleSnapshot(nextRole.RoleId, nextRole.RoleName),
                changeSetId)).ConfigureAwait(false);

            await context.SaveChangesAsync().ConfigureAwait(false);
            return new AgencyUserRoleAssignmentResult(
                AgencyUserRoleAssignmentStatus.Reassigned,
                dto.UserId,
                nextRole.RoleId,
                nextRole.RoleName,
                existing.RowVersion);
        }

        /// <summary>
        /// Deletes a mapping after locking its current role.
        /// </summary>
        private async Task<AgencyUserRoleAssignmentResult> PersistRemovalAsync(
            EfdbContext context,
            int userId,
            int actorUserId,
            byte[] originalRowVersion,
            string? removalReason)
        {
            var existing = await context.EFAgencyUserRoles
                .FirstOrDefaultAsync(assignment => assignment.UserId == userId)
                .ConfigureAwait(false);

            if (existing == null)
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, userId);

            if (!existing.RowVersion.AsSpan().SequenceEqual(originalRowVersion))
                return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.ConcurrencyConflict, userId);

            var role = await LockRoleAsync(context, existing.RoleId).ConfigureAwait(false);
            context.Entry(existing).Property(assignment => assignment.RowVersion).OriginalValue = originalRowVersion;

            var changeSetId = Guid.NewGuid();
            var now = DateTime.UtcNow;
            await RemoveOverridesAsync(context, userId, actorUserId, existing.RoleId, changeSetId, now, removalReason)
                .ConfigureAwait(false);
            context.EFAgencyUserRoles.Remove(existing);

            var previousValue = FormatRoleSnapshot(existing.RoleId, role?.RoleName);
            if (!string.IsNullOrWhiteSpace(removalReason))
                previousValue = previousValue + " | " + removalReason.Trim();

            await context.EFAgencyPermissionAuditLogs.AddAsync(BuildAudit(
                Constants.AgencyUserRoles.ActionRoleUnassigned,
                existing.RoleId,
                userId,
                actorUserId,
                now,
                previousValue,
                Constants.AgencyUserRoles.UnassignedSnapshot,
                changeSetId)).ConfigureAwait(false);

            await context.SaveChangesAsync().ConfigureAwait(false);
            return new AgencyUserRoleAssignmentResult(AgencyUserRoleAssignmentStatus.Removed, userId, existing.RoleId, role?.RoleName);
        }

        /// <summary>
        /// Locks a role row so assignment and lifecycle writes use the same order.
        /// </summary>
        private static async Task<AgencyRoleEntity?> LockRoleAsync(EfdbContext context, int roleId)
        {
            return await context.EFAgencyRoles
                .FromSqlInterpolated($"SELECT * FROM dbo.AgencyRoles WITH (UPDLOCK, HOLDLOCK) WHERE RoleId = {roleId}")
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);
        }

        /// <summary>
        /// Locks a role and accepts it only when it is active and not deleted.
        /// </summary>
        private static async Task<AgencyRoleEntity?> LockAssignableRoleAsync(EfdbContext context, int roleId)
        {
            var role = await LockRoleAsync(context, roleId).ConfigureAwait(false);
            if (role == null || !role.IsActive || role.IsDeleted)
                return null;

            return role;
        }

        /// <summary>
        /// Builds one assignment audit row. PermissionCode stays null for role assignment events.
        /// </summary>
        /// <summary>
        /// Clears or retains overrides during reassignment. Default is to remove every stored override.
        /// </summary>
        private static async Task ApplyOverrideLifecycleAsync(
            EfdbContext context,
            AgencyUserRoleAssignmentDto dto,
            AgencyUserRoleEntity existing,
            Guid changeSetId,
            DateTime changedOn)
        {
            var overrides = await context.EFAgencyUserPermissionOverrides
                .Where(item => item.UserId == dto.UserId)
                .ToListAsync()
                .ConfigureAwait(false);

            if (overrides.Count == 0)
                return;

            HashSet<string>? retained = null;
            if (!dto.ClearOverrides && dto.RetainedOverrideCodes != null)
            {
                retained = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var code in dto.RetainedOverrideCodes)
                {
                    if (InsuranceSys.Domain.Permissions.PermissionCatalog.TryGetPermission(code, out var definition))
                        retained.Add(definition.Code);
                }
            }

            var toRemove = retained == null
                ? overrides
                : overrides.Where(item => !retained.Contains(item.PermissionCode)).ToList();

            if (toRemove.Count == 0)
                return;

            foreach (var item in toRemove)
            {
                await context.EFAgencyPermissionAuditLogs.AddAsync(new AgencyPermissionAuditLogEntity
                {
                    ChangeSetId = changeSetId,
                    RoleId = dto.RoleId,
                    TargetUserId = dto.UserId,
                    PermissionCode = item.PermissionCode,
                    ActionType = InsuranceSys.Domain.Enums.PermissionAuditActionType.EmployeePermissionInherited,
                    PreviousValue = item.IsAllowed
                        ? InsuranceSys.Domain.Enums.PermissionAuditActionType.Allow
                        : InsuranceSys.Domain.Enums.PermissionAuditActionType.Deny,
                    NewValue = InsuranceSys.Domain.Enums.PermissionAuditActionType.Inherit,
                    ChangedByUserId = dto.ActorUserId,
                    ChangedOn = changedOn
                }).ConfigureAwait(false);
            }

            context.EFAgencyUserPermissionOverrides.RemoveRange(toRemove);
            existing.OverrideRevision += 1;
        }

        /// <summary>
        /// Removes overrides before the assignment row so the non-cascading foreign key stays valid.
        /// </summary>
        private static async Task RemoveOverridesAsync(
            EfdbContext context,
            int userId,
            int actorUserId,
            int roleId,
            Guid changeSetId,
            DateTime changedOn,
            string? removalReason)
        {
            var overrides = await context.EFAgencyUserPermissionOverrides
                .Where(item => item.UserId == userId)
                .ToListAsync()
                .ConfigureAwait(false);

            if (overrides.Count == 0)
                return;

            foreach (var item in overrides)
            {
                await context.EFAgencyPermissionAuditLogs.AddAsync(new AgencyPermissionAuditLogEntity
                {
                    ChangeSetId = changeSetId,
                    RoleId = roleId,
                    TargetUserId = userId,
                    PermissionCode = item.PermissionCode,
                    ActionType = InsuranceSys.Domain.Enums.PermissionAuditActionType.EmployeePermissionInherited,
                    PreviousValue = item.IsAllowed
                        ? InsuranceSys.Domain.Enums.PermissionAuditActionType.Allow
                        : InsuranceSys.Domain.Enums.PermissionAuditActionType.Deny,
                    NewValue = string.IsNullOrWhiteSpace(removalReason)
                        ? InsuranceSys.Domain.Enums.PermissionAuditActionType.Inherit
                        : InsuranceSys.Domain.Enums.PermissionAuditActionType.Inherit + " | " + removalReason.Trim(),
                    ChangedByUserId = actorUserId,
                    ChangedOn = changedOn
                }).ConfigureAwait(false);
            }

            context.EFAgencyUserPermissionOverrides.RemoveRange(overrides);
        }

        private static AgencyPermissionAuditLogEntity BuildAudit(
            string actionType,
            int roleId,
            int targetUserId,
            int actorUserId,
            DateTime changedOn,
            string previousValue,
            string newValue,
            Guid? changeSetId = null)
        {
            return new AgencyPermissionAuditLogEntity
            {
                ChangeSetId = changeSetId ?? Guid.NewGuid(),
                RoleId = roleId,
                TargetUserId = targetUserId,
                PermissionCode = null,
                ActionType = actionType,
                PreviousValue = previousValue,
                NewValue = newValue,
                ChangedByUserId = actorUserId,
                ChangedOn = changedOn
            };
        }

        /// <summary>
        /// Stores both the role id and the name snapshot used by later audit reads.
        /// </summary>
        private static string FormatRoleSnapshot(int roleId, string? roleName)
        {
            var name = string.IsNullOrWhiteSpace(roleName) ? Constants.AgencyUserRoles.UnknownRoleSnapshot : roleName.Trim();
            return roleId + ":" + name;
        }

        /// <summary>True when the submitted token is a SQL Server rowversion value.</summary>
        private static bool IsValidRowVersion(byte[]? rowVersion)
            => rowVersion is { Length: Constants.AgencyRoles.RowVersionLength };

        /// <summary>True when SQL Server rejected a second mapping for the same employee.</summary>
        private static bool IsDuplicateUserAssignment(DbUpdateException exception)
        {
            if (exception.InnerException is not SqlException sql)
                return false;

            return sql.Number is UniqueIndexViolation or UniqueConstraintViolation;
        }
        #endregion
    }
}
