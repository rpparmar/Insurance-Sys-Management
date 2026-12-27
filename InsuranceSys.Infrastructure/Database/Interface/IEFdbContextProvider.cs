namespace InsuranceSys.Infrastructure.Database.Interface
{
    /// <summary>
    /// Provides a single DbContext instance per HTTP request for the current tenant.
    /// Tenant resolution is automatic based on the authenticated user's claims.
    /// Implements IAsyncDisposable so the DI container can await async disposal without blocking.
    /// </summary>
    public interface IEFdbContextProvider : IAsyncDisposable, IDisposable
    {
        /// <summary>
        /// Gets or creates the DbContext for the current tenant in this request scope
        /// </summary>
        Task<EfdbContext> GetContextAsync();
        
        /// <summary>
        /// Gets the tenant's connection string
        /// </summary>
        Task<string> GetConnectionStringAsync();

        /// <summary>
        /// Builds a context for an explicit agency id. Does not replace the request-scoped context.
        /// The caller disposes the returned context.
        /// </summary>
        Task<EfdbContext> CreateForAgencyAsync(int agencyId, CancellationToken cancellationToken = default);
    }
}
