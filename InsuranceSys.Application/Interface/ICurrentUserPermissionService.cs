using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Evaluates catalogue permissions for the current authenticated caller.
/// No method accepts a browser-selected employee id.
/// </summary>
public interface ICurrentUserPermissionService
{
    #region Contract
    /// <summary>
    /// Resolves one request-scoped snapshot for the current caller.
    /// Repeated calls reuse the snapshot while the authenticated subject stays the same.
    /// </summary>
    Task<CurrentUserPermissionSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks one catalogue permission for the current caller.
    /// </summary>
    Task<PermissionDecision> CheckAsync(string permissionCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Requires every supplied catalogue permission. An empty collection is denied.
    /// </summary>
    Task<PermissionDecision> CheckAllAsync(
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Selects create or edit from validated server semantics, then checks that exact code.
    /// </summary>
    Task<PermissionDecision> CheckSelectedOperationAsync(
        PermissionOperationSelection selection,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Projects decisions for the supplied codes after one snapshot resolution.
    /// </summary>
    Task<IReadOnlyDictionary<string, PermissionDecision>> ProjectAsync(
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Presentation helper that reports whether any supplied code is allowed.
    /// This result cannot authorize a specific write.
    /// </summary>
    Task<bool> HasAnyForPresentationAsync(
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken = default);
    #endregion
}
