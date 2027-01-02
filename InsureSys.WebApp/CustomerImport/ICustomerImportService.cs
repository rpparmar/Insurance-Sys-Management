using Microsoft.AspNetCore.Http;

namespace Insurancesys.web.CustomerImport;

/// <summary>
/// Imports customers and policies from one uploaded workbook for a single agency.
/// </summary>
public interface ICustomerImportService
{
    #region Contract

    /// <summary>
    /// Validates the workbook, then inserts its rows for the given agency and creator.
    /// A rejected file is returned without opening the reader.
    /// </summary>
    Task<CustomerImportOutcome> ImportAsync(
        IFormFile? file,
        int agencyId,
        int userId,
        CustomerImportPermissions permissions,
        CancellationToken cancellationToken);

    #endregion
}
