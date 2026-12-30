using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Repositories
{
    /// <summary>
    /// Tenant repository that reads and saves agency role permission grants.
    /// </summary>
    public class AgencyRolePermissionRepository : SharedEFdbContextRepositoryBase, IAgencyRolePermissionService
    {
        private readonly ILogger<AgencyRolePermissionRepository> _logger;

        /// <summary>
        /// Creates the repository with the shared tenant EF provider and logger.
        /// </summary>
        public AgencyRolePermissionRepository(
            IEFdbContextProvider contextProvider,
            ILogger<AgencyRolePermissionRepository> logger) : base(contextProvider)
        {
            _logger = logger;
        }

        #region Public Methods
        /// <summary>
        /// Loads one non-deleted role and its granted permission codes without tracking.
        /// </summary>
        public async Task<AgencyRolePermissionDto?> GetRolePermissionsAsync(int roleId)
        {
            if (roleId <= 0)
                return null;

            return await ExecuteReadAsync(async context =>
            {
                var role = await context.EFAgencyRoles
                    .AsNoTracking()
                    .Where(item => item.RoleId == roleId && !item.IsDeleted)
                    .Select(item => new
                    {
                        item.RoleId,
                        item.RoleName,
                        item.Description,
                        item.IsActive,
                        item.RowVersion
                    })
                    .FirstOrDefaultAsync()
                    .ConfigureAwait(false);

                if (role == null)
                    return null;

                var grantedCodes = await context.EFAgencyRolePermissions
                    .AsNoTracking()
                    .Where(grant => grant.RoleId == roleId)
                    .Select(grant => grant.PermissionCode)
                    .ToListAsync()
                    .ConfigureAwait(false);

                LogObsoleteCodes(roleId, grantedCodes);

                return new AgencyRolePermissionDto
                {
                    RoleId = role.RoleId,
                    RoleName = role.RoleName,
                    Description = role.Description,
                    IsActive = role.IsActive,
                    RowVersion = role.RowVersion,
                    GrantedPermissionCodes = grantedCodes
                };
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Saves only the grant and revoke differences for one role inside a single transaction.
        /// </summary>
        public async Task<RolePermissionSaveResult> SaveRolePermissionsAsync(SaveAgencyRolePermissionsDto dto)
        {
            if (dto.RoleId <= 0 || dto.ActorUserId <= 0 || !IsValidRowVersion(dto.RowVersion))
                return new RolePermissionSaveResult(RolePermissionSaveStatus.InvalidRequest);

            if (dto.SelectedPermissionCodes is null)
                return new RolePermissionSaveResult(RolePermissionSaveStatus.InvalidRequest);

            if (string.IsNullOrWhiteSpace(dto.CatalogVersion)
                || !string.Equals(dto.CatalogVersion.Trim(), PermissionCatalog.Version, StringComparison.Ordinal))
            {
                return new RolePermissionSaveResult(RolePermissionSaveStatus.CatalogChanged);
            }

            if (dto.SelectedPermissionCodes.Count > PermissionCatalog.AllPermissions.Count)
                return new RolePermissionSaveResult(RolePermissionSaveStatus.InvalidPermissionSelection);

            if (!TryNormalizeSelection(dto.SelectedPermissionCodes, out var selectedCodes))
                return new RolePermissionSaveResult(RolePermissionSaveStatus.InvalidPermissionSelection);

            var dependencyResult = PermissionDependencyResolver.Validate(selectedCodes);
            if (!dependencyResult.IsValid)
            {
                return new RolePermissionSaveResult(
                    RolePermissionSaveStatus.DependencyViolation,
                    message: FormatDependencyMessage(dependencyResult));
            }

            return await ExecuteWriteAsync(async context =>
            {
                var strategy = context.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false);
                    try
                    {
                        context.ChangeTracker.Clear();
                        var result = await PersistSelectionAsync(context, dto, selectedCodes).ConfigureAwait(false);
                        if (result.Succeeded)
                            await transaction.CommitAsync().ConfigureAwait(false);
                        else
                            await transaction.RollbackAsync().ConfigureAwait(false);

                        return result;
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning(
                            "Agency role {RoleId} permission save was rejected because the row version did not match.",
                            dto.RoleId);
                        return new RolePermissionSaveResult(RolePermissionSaveStatus.ConcurrencyConflict);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogError(ex, "Agency role {RoleId} permission save failed and was rolled back.", dto.RoleId);
                        throw;
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Loads the role and grants, calculates the difference, and writes grants, revokes, audit rows, and the role token.
        /// </summary>
        private async Task<RolePermissionSaveResult> PersistSelectionAsync(
            EfdbContext context,
            SaveAgencyRolePermissionsDto dto,
            HashSet<string> selectedCodes)
        {
            var role = await context.EFAgencyRoles
                .FirstOrDefaultAsync(item => item.RoleId == dto.RoleId)
                .ConfigureAwait(false);

            if (role == null)
                return new RolePermissionSaveResult(RolePermissionSaveStatus.NotFound);

            if (role.IsDeleted)
                return new RolePermissionSaveResult(RolePermissionSaveStatus.InvalidRole);

            if (!role.RowVersion.AsSpan().SequenceEqual(dto.RowVersion))
                return new RolePermissionSaveResult(RolePermissionSaveStatus.ConcurrencyConflict);

            var existingGrants = await context.EFAgencyRolePermissions
                .Where(grant => grant.RoleId == dto.RoleId)
                .ToListAsync()
                .ConfigureAwait(false);

            var existingRecognized = existingGrants
                .Where(grant => PermissionCatalog.Exists(grant.PermissionCode))
                .ToList();
            var existingRecognizedCodes = existingRecognized
                .Select(grant => CanonicalCode(grant.PermissionCode))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            LogObsoleteCodes(dto.RoleId, existingGrants.Select(grant => grant.PermissionCode));

            var codesToGrant = selectedCodes
                .Where(code => !existingRecognizedCodes.Contains(code))
                .ToArray();
            var grantsToRevoke = existingRecognized
                .Where(grant => !selectedCodes.Contains(CanonicalCode(grant.PermissionCode)))
                .ToList();

            if (codesToGrant.Length == 0 && grantsToRevoke.Count == 0)
            {
                return new RolePermissionSaveResult(
                    RolePermissionSaveStatus.NoChanges,
                    selectedCount: selectedCodes.Count,
                    rowVersion: role.RowVersion);
            }

            if (selectedCodes.Count == 0 && existingRecognized.Count > 0 && !dto.ConfirmRemoveAll)
                return new RolePermissionSaveResult(RolePermissionSaveStatus.InvalidRequest);

            var changedOn = DateTime.UtcNow;
            var changeSetId = Guid.NewGuid();

            if (codesToGrant.Length > 0)
            {
                var newGrants = codesToGrant.Select(code => new AgencyRolePermissionEntity
                {
                    RoleId = dto.RoleId,
                    PermissionCode = code,
                    GrantedByUserId = dto.ActorUserId,
                    GrantedOn = changedOn
                });
                await context.EFAgencyRolePermissions.AddRangeAsync(newGrants).ConfigureAwait(false);
            }

            if (grantsToRevoke.Count > 0)
                context.EFAgencyRolePermissions.RemoveRange(grantsToRevoke);

            var auditRows = new List<AgencyPermissionAuditLogEntity>(codesToGrant.Length + grantsToRevoke.Count);
            foreach (var code in codesToGrant)
            {
                auditRows.Add(CreateAuditRow(
                    changeSetId,
                    dto.RoleId,
                    code,
                    PermissionAuditActionType.PermissionGranted,
                    PermissionAuditActionType.NotGranted,
                    PermissionAuditActionType.Granted,
                    dto.ActorUserId,
                    changedOn));
            }

            foreach (var grant in grantsToRevoke)
            {
                auditRows.Add(CreateAuditRow(
                    changeSetId,
                    dto.RoleId,
                    CanonicalCode(grant.PermissionCode),
                    PermissionAuditActionType.PermissionRevoked,
                    PermissionAuditActionType.Granted,
                    PermissionAuditActionType.NotGranted,
                    dto.ActorUserId,
                    changedOn));
            }

            await context.EFAgencyPermissionAuditLogs.AddRangeAsync(auditRows).ConfigureAwait(false);

            context.Entry(role).Property(item => item.RowVersion).OriginalValue = dto.RowVersion!;
            role.ModifiedByUserId = dto.ActorUserId;
            role.ModifiedOn = changedOn;

            await context.SaveChangesAsync().ConfigureAwait(false);

            return new RolePermissionSaveResult(
                RolePermissionSaveStatus.Success,
                codesToGrant.Length,
                grantsToRevoke.Count,
                selectedCodes.Count,
                role.RowVersion);
        }

        /// <summary>
        /// Rejects empty, oversized, unknown, duplicate, or non-delegable codes and returns canonical catalogue values.
        /// </summary>
        private static bool TryNormalizeSelection(IReadOnlyList<string> submittedCodes, out HashSet<string> selectedCodes)
        {
            selectedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var submitted in submittedCodes)
            {
                if (string.IsNullOrWhiteSpace(submitted))
                    return false;

                var trimmed = submitted.Trim();
                if (trimmed.Length > Constants.PermissionCatalog.PermissionCodeMaxLength)
                    return false;

                if (!PermissionCatalog.TryGetPermission(trimmed, out var definition))
                    return false;

                if (!selectedCodes.Add(definition.Code))
                    return false;
            }

            return true;
        }

        /// <summary>Returns the catalogue code when the stored value is recognized; otherwise the stored value.</summary>
        private static string CanonicalCode(string permissionCode)
        {
            return PermissionCatalog.TryGetPermission(permissionCode, out var definition)
                ? definition.Code
                : permissionCode;
        }

        /// <summary>Builds one append-only audit row for a grant or revoke.</summary>
        private static AgencyPermissionAuditLogEntity CreateAuditRow(
            Guid changeSetId,
            int roleId,
            string permissionCode,
            string actionType,
            string previousValue,
            string newValue,
            int actorUserId,
            DateTime changedOn)
        {
            return new AgencyPermissionAuditLogEntity
            {
                ChangeSetId = changeSetId,
                RoleId = roleId,
                TargetUserId = null,
                PermissionCode = permissionCode,
                ActionType = actionType,
                PreviousValue = previousValue,
                NewValue = newValue,
                ChangedByUserId = actorUserId,
                ChangedOn = changedOn
            };
        }

        /// <summary>True when the submitted token is a SQL Server rowversion value.</summary>
        private static bool IsValidRowVersion(byte[]? rowVersion)
            => rowVersion is { Length: Constants.AgencyRoles.RowVersionLength };

        /// <summary>Builds an actionable message that names each dependent permission, module, and missing prerequisite.</summary>
        private static string FormatDependencyMessage(PermissionDependencyValidationResult dependencyResult)
        {
            var details = string.Join(
                " ",
                dependencyResult.Violations.Select(violation => string.Format(
                    Constants.AgencyRoles.PermissionSaveMissingDependencyItem,
                    violation.PermissionDisplayName,
                    violation.ModuleDisplayName,
                    violation.MissingPermissionDisplayName)));

            return string.Format(Constants.AgencyRoles.PermissionSaveMissingDependencies, details);
        }

        /// <summary>Warns when stored grants include codes that the catalogue no longer registers.</summary>
        private void LogObsoleteCodes(int roleId, IEnumerable<string> permissionCodes)
        {
            var obsoleteCount = permissionCodes.Count(code => !PermissionCatalog.Exists(code));
            if (obsoleteCount == 0)
                return;

            _logger.LogWarning(
                "Agency role {RoleId} has {ObsoleteCount} stored permission codes that are not in the current catalogue.",
                roleId,
                obsoleteCount);
        }
        #endregion
    }
}
