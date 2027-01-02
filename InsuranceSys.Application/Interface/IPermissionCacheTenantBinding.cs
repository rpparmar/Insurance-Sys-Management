namespace InsuranceSys.Application.Interface;

/// <summary>
/// Request-scoped tenant routing identity used in permission cache keys.
/// </summary>
public interface IPermissionCacheTenantBinding
{
    #region Contract
    /// <summary>Verified non-secret routing fingerprint for the current request, or empty when unverified.</summary>
    string RoutingIdentity { get; }

    /// <summary>Stores the verified routing fingerprint for the current request.</summary>
    void SetRoutingIdentity(string routingIdentity);
    #endregion
}
