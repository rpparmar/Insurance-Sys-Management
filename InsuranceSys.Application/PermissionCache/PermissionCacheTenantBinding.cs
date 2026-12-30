using InsuranceSys.Application.Interface;

namespace InsuranceSys.Application.PermissionCache;

/// <summary>
/// Holds the verified tenant routing fingerprint for one request.
/// </summary>
public sealed class PermissionCacheTenantBinding : IPermissionCacheTenantBinding
{
    /// <inheritdoc />
    public string RoutingIdentity { get; private set; } = string.Empty;

    /// <inheritdoc />
    public void SetRoutingIdentity(string routingIdentity)
    {
        RoutingIdentity = routingIdentity?.Trim() ?? string.Empty;
    }
}
