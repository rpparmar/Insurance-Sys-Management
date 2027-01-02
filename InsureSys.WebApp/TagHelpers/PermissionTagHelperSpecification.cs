using InsuranceSys.Domain.Permissions;

namespace Insurancesys.web.TagHelpers;

/// <summary>
/// Validates opt-in permission attributes before any current-user shortcut is applied.
/// </summary>
internal static class PermissionTagHelperSpecification
{
    /// <summary>
    /// Accepts one registered catalogue code. Empty, unknown, or combined specifications fail closed.
    /// </summary>
    public static bool TryGetSingleCode(
        bool hasSingleAttribute,
        bool hasAllAttribute,
        bool hasAnyAttribute,
        string? permissionCode,
        out string normalizedCode)
    {
        normalizedCode = string.Empty;
        if (!hasSingleAttribute || hasAllAttribute || hasAnyAttribute)
            return false;

        return TryNormalizeRegisteredCode(permissionCode, out normalizedCode);
    }

    /// <summary>
    /// Accepts a non-empty list of registered catalogue codes for an all-of or any-of check.
    /// Any blank or unknown entry fails the whole list.
    /// </summary>
    public static bool TryGetCodeList(
        bool hasExpectedAttribute,
        bool hasConflictingAttribute,
        IEnumerable<string>? permissionCodes,
        out IReadOnlyList<string> normalizedCodes)
    {
        normalizedCodes = [];
        if (!hasExpectedAttribute || hasConflictingAttribute || permissionCodes == null)
            return false;

        var acceptedCodes = new List<string>();
        foreach (var permissionCode in permissionCodes)
        {
            if (!TryNormalizeRegisteredCode(permissionCode, out var normalizedCode))
                return false;

            acceptedCodes.Add(normalizedCode);
        }

        if (acceptedCodes.Count == 0)
            return false;

        normalizedCodes = acceptedCodes;
        return true;
    }

    private static bool TryNormalizeRegisteredCode(string? permissionCode, out string normalizedCode)
    {
        normalizedCode = string.Empty;
        if (string.IsNullOrWhiteSpace(permissionCode))
            return false;

        var trimmedCode = permissionCode.Trim();
        if (!PermissionCatalog.Exists(trimmedCode))
            return false;

        normalizedCode = trimmedCode;
        return true;
    }
}
