using Microsoft.AspNetCore.Http;

using static InsuranceSys.Domain.Constants.CustomerImport;

namespace Insurancesys.web.CustomerImport;

/// <summary>
/// Checks one uploaded workbook, then hands an accepted file to <see cref="CustomerWorkbookImporter"/>.
/// </summary>
public sealed class CustomerImportService : ICustomerImportService
{
    #region Fields & Constants

    private readonly CustomerWorkbookImporter _importer;

    #endregion

    #region Constructor

    /// <summary>Creates the service for one request.</summary>
    public CustomerImportService(CustomerWorkbookImporter importer)
    {
        _importer = importer;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc />
    public async Task<CustomerImportOutcome> ImportAsync(
        IFormFile? file,
        int agencyId,
        int userId,
        CustomerImportPermissions permissions,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        if (file is null || file.Length == 0)
            return Rejected(Messages.FileMissing);

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return Rejected(Messages.FileType);

        if (file.Length > MaxFileBytes)
            return Rejected(Messages.FileTooLarge);

        await using var stream = file.OpenReadStream();
        return await _importer.ImportAsync(stream, userId, agencyId, permissions, cancellationToken);
    }

    #endregion

    #region Private Helpers

    /// <summary>Outcome for a file that was not opened.</summary>
    private static CustomerImportOutcome Rejected(string message) =>
        new()
        {
            Success = false,
            Errors = [message]
        };

    #endregion
}
