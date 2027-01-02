using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Builds a page-level grid capability projection from developer-selected catalogue codes.
/// The current caller comes from the authenticated server context.
/// </summary>
public interface IPageGridCapabilityProjector
{
    #region Contract
    /// <summary>
    /// Resolves Edit and Delete once for the current caller.
    /// Unknown, denied, unauthenticated, or unavailable decisions fail closed.
    /// </summary>
    Task<PageGridCapabilityProjection> ProjectAsync(
        string editPermissionCode,
        string deletePermissionCode,
        CancellationToken cancellationToken = default);
    #endregion
}
