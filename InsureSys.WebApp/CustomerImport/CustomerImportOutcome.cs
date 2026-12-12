namespace Insurancesys.web.CustomerImport;

/// <summary>
/// Counts and row messages returned after an import file is accepted.
/// </summary>
public sealed class CustomerImportOutcome
{
    /// <summary>False when the file itself was rejected or could not be opened.</summary>
    public bool Success { get; init; }

    /// <summary>Rows that created a customer or a policy.</summary>
    public int Imported { get; init; }

    /// <summary>Rows skipped because the policy number was already on file.</summary>
    public int Skipped { get; init; }

    /// <summary>File-level or per-row reasons. Empty when every data row was imported or skipped.</summary>
    public IReadOnlyList<string> Errors { get; init; } = [];
}
