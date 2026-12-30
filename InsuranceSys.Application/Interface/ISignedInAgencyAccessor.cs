namespace InsuranceSys.Application.Interface;

/// <summary>
/// Reads the trusted agency id from the authenticated server context.
/// </summary>
public interface ISignedInAgencyAccessor
{
    #region Contract
    /// <summary>Returns the signed-in agency id, or null when the claim is missing or invalid.</summary>
    int? GetAgencyId();
    #endregion
}
