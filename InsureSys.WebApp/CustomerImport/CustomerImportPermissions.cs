namespace Insurancesys.web.CustomerImport;

/// <summary>
/// Effective per-row authorization decisions evaluated once per upload request
/// from the verified current-user permission snapshot.
/// </summary>
public sealed record CustomerImportPermissions(
    bool CanImportPolicies,
    bool CanEditPremium,
    bool CanEditPayment);
