namespace InsuranceSys.Application.Constants;

/// <summary>
/// Stable Company Master names used by the Phase 11F enforcement pilot.
/// </summary>
public static class CompanyMasterConstants
{
    /// <summary>Session key that stores the company name loaded for an edit form.</summary>
    public const string OriginalCompanyNameSessionKey = "Original_CompanyName";

    /// <summary>Tenant roles that may enter Company Master. SuperAdmin is excluded.</summary>
    public const string TenantCompanyRoles = "AgencyAdmin,Agent";
}
