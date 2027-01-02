namespace InsuranceSys.Application.Constants;

/// <summary>
/// Safe Company Master messages for rejected identifiers and conflicting operations.
/// </summary>
public static class CompanyMasterMessages
{
    /// <summary>Shown when a create or edit identifier is missing, malformed, or conflicting.</summary>
    public const string InvalidCompanyIdentifier = "The company request is not valid.";

    /// <summary>Cache-control value that keeps personalized Company Master responses out of shared caches.</summary>
    public const string NoStoreCacheControl = "no-store";
}
