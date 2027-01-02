namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Distinguishes a primary matrix permission from an advanced permission.
/// </summary>
public enum PermissionCategory
{
    /// <summary>Shown as a checkbox in the standard matrix columns.</summary>
    Standard = 0,

    /// <summary>Shown in the expandable advanced section for the module.</summary>
    Advanced = 1
}
