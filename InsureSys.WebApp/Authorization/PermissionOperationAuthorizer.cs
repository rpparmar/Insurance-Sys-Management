using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;

namespace Insurancesys.web.Authorization;

/// <summary>
/// Imperative permission checks for combined actions that cannot use one static attribute.
/// </summary>
public sealed class PermissionOperationAuthorizer
{
    private readonly ICurrentUserPermissionService _permissionService;

    /// <summary>
    /// Creates the authorizer with the current-user decision service.
    /// </summary>
    public PermissionOperationAuthorizer(ICurrentUserPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    /// <summary>
    /// Checks one catalogue permission for the current caller.
    /// </summary>
    public Task<PermissionDecision> AuthorizeAsync(
        string permissionCode,
        CancellationToken cancellationToken = default) =>
        _permissionService.CheckAsync(permissionCode, cancellationToken);

    /// <summary>
    /// Requires every supplied catalogue permission.
    /// </summary>
    public Task<PermissionDecision> AuthorizeAllAsync(
        IReadOnlyCollection<string> permissionCodes,
        CancellationToken cancellationToken = default) =>
        _permissionService.CheckAllAsync(permissionCodes, cancellationToken);

    /// <summary>
    /// Selects create or edit from validated server semantics, then checks that exact code.
    /// </summary>
    public Task<PermissionDecision> AuthorizeSelectedOperationAsync(
        PermissionOperationSelection selection,
        CancellationToken cancellationToken = default) =>
        _permissionService.CheckSelectedOperationAsync(selection, cancellationToken);
}
