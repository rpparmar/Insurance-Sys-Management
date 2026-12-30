namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Standard operation type used to place a permission in the matrix.
/// Advanced permissions use <see cref="Advanced"/> and appear in the expanded section.
/// </summary>
public enum PermissionAction
{
    /// <summary>Open or list the module.</summary>
    View = 0,

    /// <summary>Create a record. The matrix labels this column Add.</summary>
    Create = 1,

    /// <summary>Change an existing record.</summary>
    Edit = 2,

    /// <summary>Remove a record.</summary>
    Delete = 3,

    /// <summary>Import records from a file.</summary>
    Import = 4,

    /// <summary>Export records. Unused until an export operation exists.</summary>
    Export = 5,

    /// <summary>Operation shown in the module advanced section.</summary>
    Advanced = 6
}
