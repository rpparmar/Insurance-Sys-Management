using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Repositories
{
    /// <summary>
    /// Tenant repository for employee permission overrides. Collection writes and audit rows share one transaction.
    /// </summary>
    public class EmployeePermissionOverrideRepository : SharedEFdbContextRepositoryBase, IEmployeePermissionOverrideStore
    {
        private readonly ILogger<EmployeePermissionOverrideRepository> _logger;

        /// <summary>
        /// Creates the repository with the shared tenant EF provider and logger.
        /// </summary>
        public EmployeePermissionOverrideRepository(
            IEFdbContextProvider contextProvider,
            ILogger<EmployeePermissionOverrideRepository> logger) : base(contextProvider)
        {
            _logger = logger;
        }

        #region Public Methods
        /// <inheritdoc />
        public async Task<IReadOnlyList<EmployeePermissionOverrideDto>> GetOverridesAsync(int userId)
        {
            if (userId <= 0)
                return [];

            return await ExecuteReadAsync(async context =>
            {
                var rows = await context.EFAgencyUserPermissionOverrides
                    .AsNoTracking()
                    .Where(item => item.UserId == userId)
                    .Select(item => new { item.PermissionCode, item.IsAllowed })
                    .ToListAsync()
                    .ConfigureAwait(false);

                return (IReadOnlyList<EmployeePermissionOverrideDto>)rows
                    .Select(item => new EmployeePermissionOverrideDto
                    {
                        PermissionCode = item.PermissionCode,
                        State = item.IsAllowed ? EmployeePermissionOverrideState.Allow : EmployeePermissionOverrideState.Deny,
                        IsObsolete = !InsuranceSys.Domain.Permissions.PermissionCatalog.Exists(item.PermissionCode)
                    })
                    .ToList();
            }).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyDictionary<int, int>> GetOverrideCountsByUserIdsAsync(IReadOnlyCollection<int> userIds)
        {
            if (userIds == null || userIds.Count == 0)
                return new Dictionary<int, int>();

            var distinctIds = userIds.Where(id => id > 0).Distinct().ToArray();
            if (distinctIds.Length == 0)
                return new Dictionary<int, int>();

            return await ExecuteReadAsync(async context =>
            {
                var rows = await context.EFAgencyUserPermissionOverrides
                    .AsNoTracking()
                    .Where(item => distinctIds.Contains(item.UserId))
                    .GroupBy(item => item.UserId)
                    .Select(group => new { UserId = group.Key, Count = group.Count() })
                    .ToListAsync()
                    .ConfigureAwait(false);

                return (IReadOnlyDictionary<int, int>)rows.ToDictionary(row => row.UserId, row => row.Count);
            }).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EmployeePermissionOverrideResult> SaveOverridesAsync(
            SaveEmployeePermissionOverridesDto dto,
            IReadOnlyDictionary<string, bool> intendedOverrides,
            IReadOnlyCollection<string> obsoleteCodesToPreserve)
        {
            return await PersistAsync(dto, intendedOverrides, obsoleteCodesToPreserve, isReset: false).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EmployeePermissionOverrideResult> ResetOverridesAsync(SaveEmployeePermissionOverridesDto dto)
        {
            return await PersistAsync(
                dto,
                new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase),
                [],
                isReset: true).ConfigureAwait(false);
        }
        #endregion

        #region Private Helpers
        private async Task<EmployeePermissionOverrideResult> PersistAsync(
            SaveEmployeePermissionOverridesDto dto,
            IReadOnlyDictionary<string, bool> intendedOverrides,
            IReadOnlyCollection<string> obsoleteCodesToPreserve,
            bool isReset)
        {
            return await ExecuteWriteAsync(async context =>
            {
                var strategy = context.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false);
                    try
                    {
                        context.ChangeTracker.Clear();
                        var result = await PersistCoreAsync(context, dto, intendedOverrides, obsoleteCodesToPreserve, isReset)
                            .ConfigureAwait(false);
                        if (result.Succeeded)
                            await transaction.CommitAsync().ConfigureAwait(false);
                        else
                            await transaction.RollbackAsync().ConfigureAwait(false);

                        return result;
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning("Employee {UserId} override save was rejected because a concurrency token did not match.", dto.EmployeeUserId);
                        return new EmployeePermissionOverrideResult(EmployeePermissionOverrideStatus.StaleOverride);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogError(ex, "Employee {UserId} override save failed and was rolled back.", dto.EmployeeUserId);
                        return new EmployeePermissionOverrideResult(
                            EmployeePermissionOverrideStatus.PersistenceFailure,
                            message: Constants.EmployeePermissionOverrides.SaveFailure);
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        private async Task<EmployeePermissionOverrideResult> PersistCoreAsync(
            EfdbContext context,
            SaveEmployeePermissionOverridesDto dto,
            IReadOnlyDictionary<string, bool> intendedOverrides,
            IReadOnlyCollection<string> obsoleteCodesToPreserve,
            bool isReset)
        {
            // Lock the editor's original role before the assignment so this path matches Phase 08.
            var role = await LockRoleAsync(context, dto.RoleId).ConfigureAwait(false);
            if (role == null || role.IsDeleted)
                return new EmployeePermissionOverrideResult(EmployeePermissionOverrideStatus.InactiveRole);

            var assignment = await LockAssignmentAsync(context, dto.EmployeeUserId).ConfigureAwait(false);
            if (assignment == null)
                return new EmployeePermissionOverrideResult(EmployeePermissionOverrideStatus.MissingAssignment);

            if (assignment.RoleId != dto.RoleId
                || !assignment.RowVersion.AsSpan().SequenceEqual(dto.AssignmentRowVersion)
                || assignment.OverrideRevision != dto.OverrideRevision)
            {
                return new EmployeePermissionOverrideResult(
                    assignment.OverrideRevision != dto.OverrideRevision
                        ? EmployeePermissionOverrideStatus.StaleOverride
                        : EmployeePermissionOverrideStatus.StaleAssignment);
            }

            if (!role.RowVersion.AsSpan().SequenceEqual(dto.RoleRowVersion))
                return new EmployeePermissionOverrideResult(EmployeePermissionOverrideStatus.StaleRole);

            if (!isReset && (!role.IsActive))
                return new EmployeePermissionOverrideResult(EmployeePermissionOverrideStatus.InactiveRole);

            var existing = await context.EFAgencyUserPermissionOverrides
                .Where(item => item.UserId == dto.EmployeeUserId)
                .ToListAsync()
                .ConfigureAwait(false);

            var existingByCode = existing.ToDictionary(item => item.PermissionCode, StringComparer.OrdinalIgnoreCase);
            var intended = new Dictionary<string, bool>(intendedOverrides, StringComparer.OrdinalIgnoreCase);
            var preserve = new HashSet<string>(obsoleteCodesToPreserve, StringComparer.OrdinalIgnoreCase);

            var toInsert = new List<AgencyUserPermissionOverrideEntity>();
            var auditRows = new List<AgencyPermissionAuditLogEntity>();
            var changeSetId = Guid.NewGuid();
            var now = DateTime.UtcNow;
            var allowedCount = 0;
            var deniedCount = 0;
            var inheritedCount = 0;

            foreach (var pair in intended)
            {
                if (existingByCode.TryGetValue(pair.Key, out var current))
                {
                    if (current.IsAllowed == pair.Value)
                        continue;

                    current.IsAllowed = pair.Value;
                    current.ModifiedByUserId = dto.ActorUserId;
                    current.ModifiedOn = now;
                    if (pair.Value)
                        allowedCount++;
                    else
                        deniedCount++;

                    auditRows.Add(BuildTransitionAudit(
                        changeSetId,
                        assignment.RoleId,
                        dto.EmployeeUserId,
                        dto.ActorUserId,
                        now,
                        pair.Key,
                        pair.Value ? PermissionAuditActionType.Deny : PermissionAuditActionType.Allow,
                        pair.Value ? PermissionAuditActionType.Allow : PermissionAuditActionType.Deny,
                        pair.Value ? PermissionAuditActionType.EmployeePermissionAllowed : PermissionAuditActionType.EmployeePermissionDenied));
                }
                else
                {
                    toInsert.Add(new AgencyUserPermissionOverrideEntity
                    {
                        UserId = dto.EmployeeUserId,
                        PermissionCode = pair.Key,
                        IsAllowed = pair.Value,
                        CreatedByUserId = dto.ActorUserId,
                        CreatedOn = now
                    });
                    if (pair.Value)
                        allowedCount++;
                    else
                        deniedCount++;

                    auditRows.Add(BuildTransitionAudit(
                        changeSetId,
                        assignment.RoleId,
                        dto.EmployeeUserId,
                        dto.ActorUserId,
                        now,
                        pair.Key,
                        PermissionAuditActionType.Inherit,
                        pair.Value ? PermissionAuditActionType.Allow : PermissionAuditActionType.Deny,
                        pair.Value ? PermissionAuditActionType.EmployeePermissionAllowed : PermissionAuditActionType.EmployeePermissionDenied));
                }
            }

            var toRemove = existing
                .Where(item => !intended.ContainsKey(item.PermissionCode) && (isReset || !preserve.Contains(item.PermissionCode)))
                .ToList();

            foreach (var item in toRemove)
            {
                inheritedCount++;
                auditRows.Add(BuildTransitionAudit(
                    changeSetId,
                    assignment.RoleId,
                    dto.EmployeeUserId,
                    dto.ActorUserId,
                    now,
                    item.PermissionCode,
                    item.IsAllowed ? PermissionAuditActionType.Allow : PermissionAuditActionType.Deny,
                    PermissionAuditActionType.Inherit,
                    PermissionAuditActionType.EmployeePermissionInherited));
            }

            if (allowedCount == 0 && deniedCount == 0 && inheritedCount == 0)
            {
                return new EmployeePermissionOverrideResult(
                    EmployeePermissionOverrideStatus.NoChanges,
                    overrideRevision: assignment.OverrideRevision,
                    assignmentRowVersion: assignment.RowVersion,
                    roleRowVersion: role.RowVersion,
                    message: Constants.EmployeePermissionOverrides.Unchanged);
            }

            if (isReset)
            {
                auditRows.Insert(0, new AgencyPermissionAuditLogEntity
                {
                    ChangeSetId = changeSetId,
                    RoleId = assignment.RoleId,
                    TargetUserId = dto.EmployeeUserId,
                    PermissionCode = null,
                    ActionType = PermissionAuditActionType.EmployeePermissionOverridesReset,
                    PreviousValue = existing.Count.ToString(),
                    NewValue = PermissionAuditActionType.Inherit,
                    ChangedByUserId = dto.ActorUserId,
                    ChangedOn = now
                });
            }

            if (toInsert.Count > 0)
                await context.EFAgencyUserPermissionOverrides.AddRangeAsync(toInsert).ConfigureAwait(false);
            if (toRemove.Count > 0)
                context.EFAgencyUserPermissionOverrides.RemoveRange(toRemove);
            if (auditRows.Count > 0)
                await context.EFAgencyPermissionAuditLogs.AddRangeAsync(auditRows).ConfigureAwait(false);

            var updated = await context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE dbo.AgencyUserRoles SET OverrideRevision = OverrideRevision + 1 WHERE UserId = {dto.EmployeeUserId} AND OverrideRevision = {dto.OverrideRevision}")
                .ConfigureAwait(false);
            if (updated != 1)
                return new EmployeePermissionOverrideResult(EmployeePermissionOverrideStatus.StaleOverride);

            await context.SaveChangesAsync().ConfigureAwait(false);
            await context.Entry(assignment).ReloadAsync().ConfigureAwait(false);

            return new EmployeePermissionOverrideResult(
                isReset ? EmployeePermissionOverrideStatus.Reset : EmployeePermissionOverrideStatus.Success,
                allowedCount,
                deniedCount,
                inheritedCount,
                assignment.OverrideRevision,
                assignment.RowVersion,
                role.RowVersion,
                message: isReset ? Constants.EmployeePermissionOverrides.Reset : Constants.EmployeePermissionOverrides.Saved);
        }

        private static async Task<AgencyUserRoleEntity?> LockAssignmentAsync(EfdbContext context, int userId)
        {
            return await context.EFAgencyUserRoles
                .FromSqlInterpolated($"SELECT * FROM dbo.AgencyUserRoles WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId}")
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);
        }

        private static async Task<AgencyRoleEntity?> LockRoleAsync(EfdbContext context, int roleId)
        {
            return await context.EFAgencyRoles
                .FromSqlInterpolated($"SELECT * FROM dbo.AgencyRoles WITH (UPDLOCK, HOLDLOCK) WHERE RoleId = {roleId}")
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);
        }

        private static AgencyPermissionAuditLogEntity BuildTransitionAudit(
            Guid changeSetId,
            int roleId,
            int targetUserId,
            int actorUserId,
            DateTime changedOn,
            string permissionCode,
            string previousValue,
            string newValue,
            string actionType)
        {
            return new AgencyPermissionAuditLogEntity
            {
                ChangeSetId = changeSetId,
                RoleId = roleId,
                TargetUserId = targetUserId,
                PermissionCode = permissionCode,
                ActionType = actionType,
                PreviousValue = previousValue,
                NewValue = newValue,
                ChangedByUserId = actorUserId,
                ChangedOn = changedOn
            };
        }
        #endregion
    }
}
