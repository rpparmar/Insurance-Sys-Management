using System.Collections.Frozen;
using InsuranceSys.Domain;

namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Resolves catalogue permission prerequisites and dependents from precomputed lookups.
/// </summary>
public static class PermissionDependencyResolver
{
    #region Fields & Constants

    private static readonly FrozenDictionary<string, IReadOnlyList<string>> DirectPrerequisites;
    private static readonly FrozenDictionary<string, IReadOnlyList<string>> TransitivePrerequisites;
    private static readonly FrozenDictionary<string, IReadOnlyList<string>> DirectDependents;
    private static readonly FrozenDictionary<string, IReadOnlyList<string>> TransitiveDependents;

    #endregion

    #region Constructor

    static PermissionDependencyResolver()
    {
        var permissions = PermissionCatalog.AllPermissions;
        var directRequired = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        var reverse = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var permission in permissions)
        {
            reverse[permission.Code] = [];
            directRequired[permission.Code] = permission.RequiredPermissions
                .Select(Canonical)
                .ToArray();
        }

        foreach (var permission in permissions)
        {
            foreach (var required in directRequired[permission.Code])
            {
                if (reverse.TryGetValue(required, out var dependents))
                    dependents.Add(permission.Code);
            }
        }

        DirectPrerequisites = directRequired.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        DirectDependents = reverse.ToFrozenDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<string>)pair.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);
        TransitivePrerequisites = BuildTransitive(DirectPrerequisites);
        TransitiveDependents = BuildTransitive(DirectDependents);
    }

    #endregion

    #region Public Methods

    /// <summary>Direct prerequisites of a registered permission, or an empty list.</summary>
    public static IReadOnlyList<string> GetDirectPrerequisites(string? permissionCode) =>
        Lookup(DirectPrerequisites, permissionCode);

    /// <summary>All direct and indirect prerequisites of a registered permission.</summary>
    public static IReadOnlyList<string> GetTransitivePrerequisites(string? permissionCode) =>
        Lookup(TransitivePrerequisites, permissionCode);

    /// <summary>Permissions that list this code as a direct prerequisite.</summary>
    public static IReadOnlyList<string> GetDirectDependents(string? permissionCode) =>
        Lookup(DirectDependents, permissionCode);

    /// <summary>Permissions that depend on this code directly or indirectly.</summary>
    public static IReadOnlyList<string> GetTransitiveDependents(string? permissionCode) =>
        Lookup(TransitiveDependents, permissionCode);

    /// <summary>
    /// Forward lookup of canonical permission code to its direct prerequisites.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> GetRequiredPermissionMap() =>
        DirectPrerequisites;

    /// <summary>
    /// Checks that every selected catalogue permission includes its direct and transitive prerequisites.
    /// Unknown codes are ignored here; catalogue membership is validated separately.
    /// </summary>
    public static PermissionDependencyValidationResult Validate(IEnumerable<string>? selectedPermissionCodes)
    {
        var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (selectedPermissionCodes != null)
        {
            foreach (var code in selectedPermissionCodes)
            {
                if (PermissionCatalog.TryGetPermission(code, out var definition))
                    selected.Add(definition.Code);
            }
        }

        var violations = new List<PermissionDependencyViolation>();
        foreach (var code in selected)
        {
            if (!PermissionCatalog.TryGetPermission(code, out var permission))
                continue;

            PermissionCatalog.TryGetModule(permission.ModuleKey, out var module);
            foreach (var required in GetTransitivePrerequisites(permission.Code))
            {
                if (selected.Contains(required))
                    continue;

                PermissionCatalog.TryGetPermission(required, out var missing);
                violations.Add(new PermissionDependencyViolation
                {
                    PermissionCode = permission.Code,
                    PermissionDisplayName = permission.DisplayName,
                    MissingPermissionCode = required,
                    MissingPermissionDisplayName = missing?.DisplayName ?? required,
                    ModuleKey = permission.ModuleKey,
                    ModuleDisplayName = module?.DisplayName ?? permission.ModuleKey
                });
            }
        }

        return new PermissionDependencyValidationResult(violations);
    }

    /// <summary>
    /// Builds a short requirement sentence from catalogue display names.
    /// </summary>
    public static string? DescribePrerequisites(string? permissionCode)
    {
        var required = GetDirectPrerequisites(permissionCode);
        if (required.Count == 0)
            return null;

        var names = required
            .Select(code => PermissionCatalog.TryGetPermission(code, out var definition) ? definition.DisplayName : code)
            .ToArray();

        if (names.Length == 1)
            return string.Format(Constants.PermissionCatalog.RequiresOnePermission, names[0]);

        if (names.Length == 2)
            return string.Format(Constants.PermissionCatalog.RequiresTwoPermissions, names[0], names[1]);

        return string.Format(
            Constants.PermissionCatalog.RequiresManyPermissions,
            string.Join(", ", names[..^1]),
            names[^1]);
    }

    #endregion

    #region Private Helpers

    private static IReadOnlyList<string> Lookup(
        FrozenDictionary<string, IReadOnlyList<string>> source,
        string? permissionCode)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
            return [];

        return source.TryGetValue(permissionCode.Trim(), out var values) ? values : [];
    }

    private static string Canonical(string permissionCode) =>
        PermissionCatalog.TryGetPermission(permissionCode, out var definition)
            ? definition.Code
            : permissionCode;

    private static FrozenDictionary<string, IReadOnlyList<string>> BuildTransitive(
        FrozenDictionary<string, IReadOnlyList<string>> direct)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var code in direct.Keys)
            result[code] = CollectTransitive(code, direct);

        return result.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<string> CollectTransitive(
        string startCode,
        FrozenDictionary<string, IReadOnlyList<string>> direct)
    {
        var collected = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>();
        pending.Push(startCode);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!direct.TryGetValue(current, out var nextCodes))
                continue;

            foreach (var next in nextCodes)
            {
                if (!seen.Add(next))
                    continue;

                collected.Add(next);
                pending.Push(next);
            }
        }

        return collected;
    }

    #endregion
}
