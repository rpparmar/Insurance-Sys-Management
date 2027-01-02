namespace InsuranceSys.Application.DTO
{
    /// <summary>
    /// Outcome of saving role permission grants.
    /// </summary>
    public enum RolePermissionSaveStatus
    {
        /// <summary>Grants were inserted or removed and the role rowversion advanced.</summary>
        Success = 0,

        /// <summary>The submitted selection matched the stored recognized grants.</summary>
        NoChanges = 1,

        /// <summary>The role id does not match a role in this tenant.</summary>
        NotFound = 2,

        /// <summary>The role exists but is already soft-deleted.</summary>
        InvalidRole = 3,

        /// <summary>The submitted permission codes failed catalogue validation.</summary>
        InvalidPermissionSelection = 4,

        /// <summary>The submitted RowVersion does not match the stored role.</summary>
        ConcurrencyConflict = 5,

        /// <summary>The request is missing a required identifier, token, collection, or catalogue version.</summary>
        InvalidRequest = 6,

        /// <summary>The page was opened against a different permission catalogue.</summary>
        CatalogChanged = 7
    }

    /// <summary>
    /// Result of a role permission save, including grant counts and the resulting rowversion.
    /// </summary>
    public sealed class RolePermissionSaveResult
    {
        /// <summary>Creates a result for the given status.</summary>
        public RolePermissionSaveResult(
            RolePermissionSaveStatus status,
            int grantedCount = 0,
            int revokedCount = 0,
            int selectedCount = 0,
            byte[]? rowVersion = null)
        {
            Status = status;
            GrantedCount = grantedCount;
            RevokedCount = revokedCount;
            SelectedCount = selectedCount;
            RowVersion = rowVersion ?? [];
        }

        /// <summary>What happened.</summary>
        public RolePermissionSaveStatus Status { get; }

        /// <summary>Number of permissions inserted by this save.</summary>
        public int GrantedCount { get; }

        /// <summary>Number of recognized permissions removed by this save.</summary>
        public int RevokedCount { get; }

        /// <summary>Number of recognized permissions selected after this save.</summary>
        public int SelectedCount { get; }

        /// <summary>Role rowversion after the save, or the current token when nothing changed.</summary>
        public byte[] RowVersion { get; }

        /// <summary>True when the save succeeded or detected no changes.</summary>
        public bool Succeeded => Status is RolePermissionSaveStatus.Success or RolePermissionSaveStatus.NoChanges;
    }
}
