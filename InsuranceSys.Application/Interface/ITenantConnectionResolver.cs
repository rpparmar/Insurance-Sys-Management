namespace InsuranceSys.Application.Interface
{
    public interface ITenantConnectionResolver
    {
        Task<string> GetConnectionStringAsync(int agencyId);
        Task InvalidateAsync(int agencyId);

        /// <summary>
        /// Verifies that the current Master registration is active and matches any cached tenant connection.
        /// Returns a non-secret routing fingerprint, or null when the binding cannot be trusted.
        /// </summary>
        Task<string?> GetVerifiedTenantRoutingIdentityAsync(int agencyId);
    }
}
