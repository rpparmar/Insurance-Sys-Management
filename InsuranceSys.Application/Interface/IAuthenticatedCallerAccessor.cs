using InsuranceSys.Application.DTO;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Reads the authenticated caller from the current server context.
/// </summary>
public interface IAuthenticatedCallerAccessor
{
    #region Contract
    /// <summary>
    /// Returns the current authenticated caller. Posted employee ids are ignored.
    /// </summary>
    AuthenticatedCaller GetCaller();
    #endregion
}
