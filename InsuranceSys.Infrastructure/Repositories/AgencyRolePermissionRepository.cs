using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Domain.Permissions;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InsuranceSys.Infrastructure.Repositories
{
    /// <summary>
    /// Tenant repository that reads and saves agency role permission grants.
    /// </summary>
    public class AgencyRolePermissionRepository : SharedEFdbContextRepositoryBase, IAgencyRolePermissionService
    {
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;
        private const string RoleNameUniqueIndex = "UX_AgencyRoles_RoleName_NotDeleted";

        private readonly ILogger<AgencyRolePermissionRepository> _logger;
        private readonly InsuranceSys.Application.Interface.IPermissionCacheInvalidator _permissionCacheInvalidator;

        /// <summary>
        /// Creates the repository with the shared tenant EF provider and logger.
        /// </summary>
        public AgencyRolePermissionRepository(
            IEFdbContextProvider contextProvider,
            ILogger<AgencyRolePermissionRepository> logger,
            InsuranceSys.Application.Interface.IPermissionCacheInvalidator permissionCacheInvalidator) : base(contextProvider)
        {
            _logger = logger;
            _permissionCacheInvalidator = permissionCacheInvalidator;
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

            var saveResult = await ExecuteWriteAsync(async context =>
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

            if (saveResult.Status == RolePermissionSaveStatus.Success)
            {
                await _permissionCacheInvalidator
                    .AfterRoleCommittedAsync(dto.RoleId, dto.RowVersion)
                    .ConfigureAwait(false);
            }

            return saveResult;
        }

        /// <summary>
        /// Loads a non-deleted source role and its grants for Clone Role without writing tenant data.
        /// </summary>
        public Task<AgencyRolePermissionDto?> GetRoleForCloneAsync(int sourceRoleId)
            => GetRolePermissionsAsync(sourceRoleId);

        /// <summary>
        /// Creates a new active role and its selected grants in one tenant transaction.
        /// The source role rowversion is checked and is not advanced by the clone.
        /// </summary>
        public async Task<CloneAgencyRoleResult> CloneRoleAsync(CloneAgencyRoleDto dto)
        {
            if (dto.ActorUserId <= 0 || dto.SourceRoleId <= 0 || !IsValidRowVersion(dto.SourceRoleRowVersion))
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidRequest);

            var roleName = NormalizeRoleName(dto.NewRoleName);
            if (roleName.Length == 0 || roleName.Length > Constants.AgencyRoles.RoleNameMaxLength)
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidRoleName);

            var description = NormalizeDescription(dto.Description);
            if (description is { Length: > Constants.AgencyRoles.DescriptionMaxLength })
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidRequest);

            if (dto.SelectedPermissionCodes is null)
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidRequest);

            if (string.IsNullOrWhiteSpace(dto.CatalogVersion)
                || !string.Equals(dto.CatalogVersion.Trim(), PermissionCatalog.Version, StringComparison.Ordinal))
            {
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.CatalogChanged);
            }

            if (dto.SelectedPermissionCodes.Count > PermissionCatalog.AllPermissions.Count)
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidPermissionSelection);

            if (!TryNormalizeSelection(dto.SelectedPermissionCodes, out var selectedCodes))
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidPermissionSelection);

            if (selectedCodes.Count == 0 && !dto.ConfirmCreateWithoutPermissions)
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidRequest, message: Constants.AgencyRoles.CloneEmptySelectionRequired);

            var dependencyResult = PermissionDependencyResolver.Validate(selectedCodes);
            if (!dependencyResult.IsValid)
            {
                return new CloneAgencyRoleResult(
                    CloneAgencyRoleStatus.DependencyViolation,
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
                        var result = await PersistCloneAsync(context, dto, roleName, description, selectedCodes).ConfigureAwait(false);
                        if (result.Succeeded)
                            await transaction.CommitAsync().ConfigureAwait(false);
                        else
                            await transaction.RollbackAsync().ConfigureAwait(false);

                        return result;
                    }
                    catch (DbUpdateException ex) when (IsRoleNameUniqueViolation(ex))
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogWarning("Agency role clone hit the unique role-name index.");
                        return new CloneAgencyRoleResult(CloneAgencyRoleStatus.DuplicateName);
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync().ConfigureAwait(false);
                        _logger.LogError(ex, "Agency role clone from source {SourceRoleId} failed and was rolled back.", dto.SourceRoleId);
                        throw;
                    }
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        #endregion

        #region Private Helpers
        /// <summary>
        /// Locks the source role, validates its current state, and writes the new role, grants, and audit rows.
        /// </summary>
        private async Task<CloneAgencyRoleResult> PersistCloneAsync(
            EfdbContext context,
            CloneAgencyRoleDto dto,
            string roleName,
            string? description,
            HashSet<string> selectedCodes)
        {
            var source = await context.EFAgencyRoles
                .FromSqlInterpolated($"SELECT * FROM dbo.AgencyRoles WITH (UPDLOCK, HOLDLOCK) WHERE RoleId = {dto.SourceRoleId}")
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);

            if (source == null || source.IsDeleted)
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.InvalidSourceRole);

            if (!source.RowVersion.AsSpan().SequenceEqual(dto.SourceRoleRowVersion))
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.ConcurrencyConflict);

            if (string.Equals(source.RoleName.Trim(), roleName, StringComparison.OrdinalIgnoreCase))
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.DuplicateName, message: Constants.AgencyRoles.CloneRoleNameMustDiffer);

            var comparison = roleName.ToLowerInvariant();
            var duplicateExists = await context.EFAgencyRoles
                .AnyAsync(role => !role.IsDeleted && role.RoleName.ToLower() == comparison)
                .ConfigureAwait(false);
            if (duplicateExists)
                return new CloneAgencyRoleResult(CloneAgencyRoleStatus.DuplicateName);

            var createdOn = DateTime.UtcNow;
            var changeSetId = Guid.NewGuid();
            var newRole = new AgencyRoleEntity
            {
                RoleName = roleName,
                Description = description,
                IsActive = true,
                IsDeleted = false,
                CreatedByUserId = dto.ActorUserId,
                CreatedOn = createdOn,
                ModifiedByUserId = null,
                ModifiedOn = null
            };

            await context.EFAgencyRoles.AddAsync(newRole).ConfigureAwait(false);
            await context.SaveChangesAsync().ConfigureAwait(false);

            if (selectedCodes.Count > 0)
            {
                var grants = selectedCodes.Select(code => new AgencyRolePermissionEntity
                {
                    RoleId = newRole.RoleId,
                    PermissionCode = code,
                    GrantedByUserId = dto.ActorUserId,
                    GrantedOn = createdOn
                });
                await context.EFAgencyRolePermissions.AddRangeAsync(grants).ConfigureAwait(false);
            }

            var auditRows = new List<AgencyPermissionAuditLogEntity>(selectedCodes.Count + 1)
            {
                new()
                {
                    ChangeSetId = changeSetId,
                    RoleId = newRole.RoleId,
                    TargetUserId = null,
                    PermissionCode = null,
                    ActionType = PermissionAuditActionType.RoleCloned,
                    PreviousValue = TruncateAuditValue($"RoleId={source.RoleId}; RoleName={source.RoleName}"),
                    NewValue = TruncateAuditValue($"RoleId={newRole.RoleId}; RoleName={newRole.RoleName}"),
                    ChangedByUserId = dto.ActorUserId,
                    ChangedOn = createdOn
                }
            };

            foreach (var code in selectedCodes)
            {
                auditRows.Add(CreateAuditRow(
                    changeSetId,
                    newRole.RoleId,
                    code,
                    PermissionAuditActionType.PermissionGranted,
                    PermissionAuditActionType.NotGranted,
                    PermissionAuditActionType.Granted,
                    dto.ActorUserId,
                    createdOn));
            }

            await context.EFAgencyPermissionAuditLogs.AddRangeAsync(auditRows).ConfigureAwait(false);
            await context.SaveChangesAsync().ConfigureAwait(false);

            return new CloneAgencyRoleResult(
                CloneAgencyRoleStatus.Success,
                newRole.RoleId,
                selectedCodes.Count);
        }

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

        /// <summary>Keeps audit text inside the stored 500-character limit.</summary>
        private static string TruncateAuditValue(string value)
            => value.Length <= 500 ? value : value[..500];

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
