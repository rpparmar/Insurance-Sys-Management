namespace InsuranceSys.Application.Constants;

/// <summary>
/// Opt-in DataTables capability attribute names and exact boolean text used by Phase 11E.
/// </summary>
public static class PermissionGridConstants
{
    /// <summary>Marks a table as a protected grid. Absent means the grid stays on legacy rendering.</summary>
    public const string ProtectedAttributeName = "data-ins-grid-protected";

    /// <summary>Exact text that enables a protected grid. Any other value fails closed.</summary>
    public const string ProtectedAttributeTrueValue = "true";

    /// <summary>Page-level Edit capability. Only the exact text <c>true</c> enables Edit.</summary>
    public const string CanEditAttributeName = "data-ins-can-edit";

    /// <summary>Page-level Delete capability. Only the exact text <c>true</c> enables Delete.</summary>
    public const string CanDeleteAttributeName = "data-ins-can-delete";

    /// <summary>Exact attribute text that enables an opted-in action.</summary>
    public const string EnabledAttributeValue = "true";

    /// <summary>Exact attribute text written when an opted-in action is denied.</summary>
    public const string DisabledAttributeValue = "false";

    /// <summary>CSS class of the optional non-executable JSON capability block.</summary>
    public const string CapabilityJsonClassName = "ins-grid-capabilities";

    /// <summary>JSON property for the Edit capability. The parser accepts a real boolean only.</summary>
    public const string CanEditJsonPropertyName = "canEdit";

    /// <summary>JSON property for the Delete capability. The parser accepts a real boolean only.</summary>
    public const string CanDeleteJsonPropertyName = "canDelete";

    /// <summary>JSON block attribute that names the table selector this projection belongs to.</summary>
    public const string CapabilityJsonTargetAttributeName = "data-ins-grid-target";
}
