using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Permissions;

namespace InsuranceSys.Application;

/// <summary>
/// Projects page-level grid flags through the current-user permission service.
/// </summary>
public sealed class PageGridCapabilityProjector : IPageGridCapabilityProjector
{
    private readonly ICurrentUserPermissionService _permissionService;

    /// <summary>
    /// Creates the projector with the request-scoped current-user decision service.
    /// </summary>
    public PageGridCapabilityProjector(ICurrentUserPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    #region Public Methods
    /// <inheritdoc />
    public async Task<PageGridCapabilityProjection> ProjectAsync(
        string editPermissionCode,
        string deletePermissionCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedEditCode = NormalizeCatalogueCode(editPermissionCode);
        var normalizedDeleteCode = NormalizeCatalogueCode(deletePermissionCode);
        if (normalizedEditCode == null && normalizedDeleteCode == null)
            return PageGridCapabilityProjection.Denied();

        var requestedCodes = new List<string>(2);
        if (normalizedEditCode != null)
            requestedCodes.Add(normalizedEditCode);
        if (normalizedDeleteCode != null
            && !requestedCodes.Contains(normalizedDeleteCode, StringComparer.OrdinalIgnoreCase))
        {
            requestedCodes.Add(normalizedDeleteCode);
        }

        var decisions = await _permissionService
            .ProjectAsync(requestedCodes, cancellationToken)
            .ConfigureAwait(false);

        return new PageGridCapabilityProjection
        {
            CanEdit = IsAllowed(decisions, normalizedEditCode),
            CanDelete = IsAllowed(decisions, normalizedDeleteCode)
        };
    }
    #endregion

    #region Private Helpers
    private static string? NormalizeCatalogueCode(string? permissionCode)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
            return null;

        var normalizedCode = permissionCode.Trim();
        return PermissionCatalog.Exists(normalizedCode) ? normalizedCode : null;
    }

    private static bool IsAllowed(
        IReadOnlyDictionary<string, PermissionDecision> decisions,
        string? permissionCode)
    {
        if (permissionCode == null)
            return false;

        return decisions.TryGetValue(permissionCode, out var decision) && decision.IsAllowed;
    }
    #endregion
}
