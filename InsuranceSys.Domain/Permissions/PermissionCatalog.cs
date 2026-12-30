using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;
using InsuranceSys.Domain;

namespace InsuranceSys.Domain.Permissions;

/// <summary>
/// Central, immutable permission catalogue shared by every agency.
/// Definitions live in application code. Grants are not stored here.
/// </summary>
public static class PermissionCatalog
{
    #region Fields & Constants

    /// <summary>Business operations group key.</summary>
    public const string BusinessOperationsGroupKey = "BusinessOperations";

    /// <summary>Documents and communication group key.</summary>
    public const string DocumentsAndCommunicationGroupKey = "DocumentsAndCommunication";

    /// <summary>Masters group key.</summary>
    public const string MastersGroupKey = "Masters";

    private const string BusinessOperationsGroupName = "BUSINESS OPERATIONS";
    private const string DocumentsAndCommunicationGroupName = "DOCUMENTS AND COMMUNICATION";
    private const string MastersGroupName = "MASTERS";

    private static readonly PermissionAction[] StandardActionOrder =
    [
        PermissionAction.View,
        PermissionAction.Create,
        PermissionAction.Edit,
        PermissionAction.Delete,
        PermissionAction.Import,
        PermissionAction.Export
    ];

    #endregion

    #region Properties

    /// <summary>Modules in display order.</summary>
    public static IReadOnlyList<PermissionModuleDefinition> Modules { get; }

    /// <summary>Permissions in module order, then permission order.</summary>
    public static IReadOnlyList<PermissionDefinition> AllPermissions { get; }

    /// <summary>Standard matrix columns that at least one permission uses.</summary>
    public static IReadOnlyList<PermissionAction> StandardActions { get; }

    /// <summary>
    /// Deterministic catalogue fingerprint. A permission matrix opened against an older catalogue must reload before save.
    /// </summary>
    public static string Version { get; }

    private static readonly FrozenDictionary<string, PermissionDefinition> PermissionsByCode;
    private static readonly FrozenDictionary<string, PermissionModuleDefinition> ModulesByKey;

    #endregion

    #region Constructor

    static PermissionCatalog()
    {
        Modules = BuildModules();
        AllPermissions = Modules.SelectMany(module => module.Permissions).ToArray();
        Validate(Modules, AllPermissions);
        StandardActions = StandardActionOrder
            .Where(action => AllPermissions.Any(permission =>
                permission.Category == PermissionCategory.Standard && permission.Action == action))
            .ToArray();
        PermissionsByCode = AllPermissions.ToFrozenDictionary(
            permission => permission.Code,
            StringComparer.OrdinalIgnoreCase);
        ModulesByKey = Modules.ToFrozenDictionary(
            module => module.ModuleKey,
            StringComparer.OrdinalIgnoreCase);
        Version = ComputeVersion(AllPermissions);
        ValidateDependencies(AllPermissions);
    }

    #endregion

    #region Public Methods

    /// <summary>True when the code matches a registered permission, ignoring case.</summary>
    public static bool Exists(string? code) =>
        !string.IsNullOrWhiteSpace(code) && PermissionsByCode.ContainsKey(code.Trim());

    /// <summary>Looks up a permission by code, ignoring case.</summary>
    public static bool TryGetPermission(string? code, out PermissionDefinition definition)
    {
        if (!string.IsNullOrWhiteSpace(code)
            && PermissionsByCode.TryGetValue(code.Trim(), out var match))
        {
            definition = match;
            return true;
        }

        definition = null!;
        return false;
    }

    /// <summary>Looks up a module by key, ignoring case.</summary>
    public static bool TryGetModule(string? moduleKey, out PermissionModuleDefinition module)
    {
        if (!string.IsNullOrWhiteSpace(moduleKey)
            && ModulesByKey.TryGetValue(moduleKey.Trim(), out var match))
        {
            module = match;
            return true;
        }

        module = null!;
        return false;
    }

    /// <summary>Standard permissions for a module, or an empty list when the module is unknown.</summary>
    public static IReadOnlyList<PermissionDefinition> GetStandardPermissions(string? moduleKey)
    {
        if (!TryGetModule(moduleKey, out var module))
            return [];

        return module.Permissions
            .Where(permission => permission.Category == PermissionCategory.Standard)
            .ToArray();
    }

    /// <summary>Advanced permissions for a module, or an empty list when the module is unknown.</summary>
    public static IReadOnlyList<PermissionDefinition> GetAdvancedPermissions(string? moduleKey)
    {
        if (!TryGetModule(moduleKey, out var module))
            return [];

        return module.Permissions
            .Where(permission => permission.Category == PermissionCategory.Advanced)
            .ToArray();
    }

    #endregion

    #region Private Helpers

    private static IReadOnlyList<PermissionModuleDefinition> BuildModules()
    {
        return
        [
            Module(
                "Dashboard",
                "Dashboard",
                "Open the dashboard and its widgets.",
                "fas fa-tachometer-alt",
                10,
                BusinessOperationsGroupKey,
                BusinessOperationsGroupName,
                [
                    Standard(Permissions.Dashboard.View, "View Dashboard", "Open the dashboard page.", "Dashboard", PermissionAction.View, 10),
                    Advanced(Permissions.Dashboard.ViewStatistics, "View Statistics", "See dashboard statistic tiles.", "Dashboard", 20, Permissions.Dashboard.View),
                    Advanced(Permissions.Dashboard.ViewSalesCharts, "View Sales Charts", "See dashboard sales charts.", "Dashboard", 30, Permissions.Dashboard.View),
                    Advanced(Permissions.Dashboard.ViewRenewals, "View Renewals", "See upcoming renewals and due premium.", "Dashboard", 40, Permissions.Dashboard.View),
                    Advanced(Permissions.Dashboard.ViewFollowUps, "View Follow-ups", "See today's lead follow-ups.", "Dashboard", 50, Permissions.Dashboard.View),
                    Advanced(Permissions.Dashboard.ViewOccasions, "View Occasions", "See birthday and anniversary occasions.", "Dashboard", 60, Permissions.Dashboard.View)
                ]),
            Module(
                "Customers",
                "Customers",
                "Customer listing, records, import, and assignment.",
                "fas fa-users",
                20,
                BusinessOperationsGroupKey,
                BusinessOperationsGroupName,
                [
                    Standard(Permissions.Customers.View, "View Customers", "Open the customer listing.", "Customers", PermissionAction.View, 10),
                    Standard(Permissions.Customers.Create, "Add Customer", "Create a customer.", "Customers", PermissionAction.Create, 20, Permissions.Customers.View),
                    Standard(Permissions.Customers.Edit, "Edit Customer", "Edit a customer.", "Customers", PermissionAction.Edit, 30, Permissions.Customers.View),
                    Standard(Permissions.Customers.Delete, "Delete Customer", "Delete a customer.", "Customers", PermissionAction.Delete, 40, Permissions.Customers.View),
                    Standard(Permissions.Customers.Import, "Import Customers", "Import customers from a workbook.", "Customers", PermissionAction.Import, 50, Permissions.Customers.View),
                    Advanced(Permissions.Customers.Assign, "Assign Customers", "Assign a customer to a sub user.", "Customers", 60, Permissions.Customers.View),
                    Advanced(Permissions.Customers.ViewContactDetails, "View Contact Details", "See customer phone, email, and address.", "Customers", 70, Permissions.Customers.View),
                    Advanced(Permissions.Customers.EditContactDetails, "Edit Contact Details", "Change customer phone, email, and address.", "Customers", 80, Permissions.Customers.Edit, Permissions.Customers.ViewContactDetails),
                    Advanced(Permissions.Customers.DownloadImportTemplate, "Download Import Template", "Download the customer import template.", "Customers", 90, Permissions.Customers.Import),
                    Advanced(Permissions.Customers.UpdateStatus, "Activate or Deactivate Customers", "Activate or deactivate a customer from the listing.", "Customers", 100, Permissions.Customers.View)
                ]),
            Module(
                "Leads",
                "Leads",
                "Lead listing, records, assignment, and conversion.",
                "fas fa-user-plus",
                30,
                BusinessOperationsGroupKey,
                BusinessOperationsGroupName,
                [
                    Standard(Permissions.Leads.View, "View Leads", "Open the lead listing.", "Leads", PermissionAction.View, 10),
                    Standard(Permissions.Leads.Create, "Add Lead", "Create a lead.", "Leads", PermissionAction.Create, 20, Permissions.Leads.View),
                    Standard(Permissions.Leads.Edit, "Edit Lead", "Edit a lead.", "Leads", PermissionAction.Edit, 30, Permissions.Leads.View),
                    Standard(Permissions.Leads.Delete, "Delete Lead", "Delete a lead.", "Leads", PermissionAction.Delete, 40, Permissions.Leads.View),
                    Advanced(Permissions.Leads.Assign, "Assign Leads", "Assign a lead to a sub user.", "Leads", 50, Permissions.Leads.View),
                    Advanced(Permissions.Leads.Convert, "Convert Leads", "Convert a lead to a customer.", "Leads", 60, Permissions.Leads.View)
                ]),
            Module(
                "Policies",
                "Policies",
                "Customer policies, premium, payment, and reminder preferences.",
                "fas fa-file-contract",
                40,
                BusinessOperationsGroupKey,
                BusinessOperationsGroupName,
                [
                    Standard(Permissions.Policies.View, "View Policies", "Open customer policies.", "Policies", PermissionAction.View, 10, Permissions.Customers.View),
                    Standard(Permissions.Policies.Create, "Add Policy", "Add a policy.", "Policies", PermissionAction.Create, 20, Permissions.Policies.View),
                    Standard(Permissions.Policies.Edit, "Edit Policy", "Edit a policy.", "Policies", PermissionAction.Edit, 30, Permissions.Policies.View),
                    Standard(Permissions.Policies.Delete, "Delete Policy", "Delete a policy.", "Policies", PermissionAction.Delete, 40, Permissions.Policies.View),
                    Advanced(Permissions.Policies.ViewPremium, "View Premium", "See policy premium amounts.", "Policies", 50, Permissions.Policies.View),
                    Advanced(Permissions.Policies.EditPremium, "Edit Premium", "Change policy premium amounts.", "Policies", 60, Permissions.Policies.ViewPremium, Permissions.Policies.Edit),
                    Advanced(Permissions.Policies.ViewPayment, "View Payment Details", "See policy payment details.", "Policies", 70, Permissions.Policies.View),
                    Advanced(Permissions.Policies.EditPayment, "Edit Payment Details", "Change policy payment details.", "Policies", 80, Permissions.Policies.ViewPayment, Permissions.Policies.Edit),
                    Advanced(Permissions.Policies.ManageRenewalPreferences, "Manage Renewal Preferences", "Change policy and customer reminder preferences.", "Policies", 90, Permissions.Policies.Edit)
                ]),
            Module(
                "Documents",
                "Documents",
                "Customer and policy document files.",
                "fas fa-folder-open",
                50,
                DocumentsAndCommunicationGroupKey,
                DocumentsAndCommunicationGroupName,
                [
                    Standard(Permissions.Documents.View, "View Documents", "List documents.", "Documents", PermissionAction.View, 10, Permissions.Customers.View),
                    Standard(Permissions.Documents.Upload, "Upload Documents", "Upload documents.", "Documents", PermissionAction.Create, 20, Permissions.Documents.View),
                    Standard(Permissions.Documents.Delete, "Delete Documents", "Remove a document.", "Documents", PermissionAction.Delete, 30, Permissions.Documents.View),
                    Advanced(Permissions.Documents.Download, "Download Documents", "Download or open a stored document.", "Documents", 40, Permissions.Documents.View)
                ]),
            Module(
                "Communications",
                "Communications",
                "Send customer reminders by email, SMS, or WhatsApp.",
                "fas fa-bell",
                60,
                DocumentsAndCommunicationGroupKey,
                DocumentsAndCommunicationGroupName,
                [
                    Advanced(Permissions.Reminders.SendEmail, "Send Email Reminder", "Send a reminder by email.", "Communications", 10, Permissions.Customers.View, Permissions.Dashboard.View),
                    Advanced(Permissions.Reminders.SendSMS, "Send SMS Reminder", "Send a reminder by SMS.", "Communications", 20, Permissions.Customers.View, Permissions.Dashboard.View),
                    Advanced(Permissions.Reminders.SendWhatsApp, "Send WhatsApp Reminder", "Send a reminder by WhatsApp.", "Communications", 30, Permissions.Customers.View, Permissions.Dashboard.View)
                ]),
            MasterModule("Companies", "Company Master", "Company master records.", "fas fa-building", 70,
                Permissions.Companies.View, Permissions.Companies.Create, Permissions.Companies.Edit, Permissions.Companies.Delete, "company"),
            MasterModule("InsuranceTypes", "Insurance Type Master", "Insurance type master records.", "fas fa-shield-alt", 80,
                Permissions.InsuranceTypes.View, Permissions.InsuranceTypes.Create, Permissions.InsuranceTypes.Edit, Permissions.InsuranceTypes.Delete, "insurance type"),
            MasterModule("Countries", "Country Master", "Country master records.", "fas fa-globe", 90,
                Permissions.Countries.View, Permissions.Countries.Create, Permissions.Countries.Edit, Permissions.Countries.Delete, "country"),
            MasterModule("States", "State Master", "State master records.", "fas fa-map-marker-alt", 100,
                Permissions.States.View, Permissions.States.Create, Permissions.States.Edit, Permissions.States.Delete, "state"),
            MasterModule("LeadStatuses", "Lead Status Master", "Lead status master records.", "fas fa-flag", 110,
                Permissions.LeadStatuses.View, Permissions.LeadStatuses.Create, Permissions.LeadStatuses.Edit, Permissions.LeadStatuses.Delete, "lead status")
        ];
    }

    private static PermissionModuleDefinition MasterModule(
        string moduleKey,
        string displayName,
        string description,
        string iconClass,
        int displayOrder,
        string viewCode,
        string createCode,
        string editCode,
        string deleteCode,
        string noun)
    {
        return Module(
            moduleKey,
            displayName,
            description,
            iconClass,
            displayOrder,
            MastersGroupKey,
            MastersGroupName,
            [
                Standard(viewCode, $"View {displayName}", $"Open the {noun} listing.", moduleKey, PermissionAction.View, 10),
                Standard(createCode, $"Add {noun}", $"Create a {noun}.", moduleKey, PermissionAction.Create, 20, viewCode),
                Standard(editCode, $"Edit {noun}", $"Edit a {noun}, including its active flag.", moduleKey, PermissionAction.Edit, 30, viewCode),
                Standard(deleteCode, $"Delete {noun}", $"Delete a {noun}.", moduleKey, PermissionAction.Delete, 40, viewCode)
            ]);
    }

    private static PermissionModuleDefinition Module(
        string moduleKey,
        string displayName,
        string description,
        string iconClass,
        int displayOrder,
        string groupKey,
        string groupDisplayName,
        IReadOnlyList<PermissionDefinition> permissions)
    {
        return new PermissionModuleDefinition
        {
            ModuleKey = moduleKey,
            DisplayName = displayName,
            Description = description,
            IconClass = iconClass,
            DisplayOrder = displayOrder,
            GroupKey = groupKey,
            GroupDisplayName = groupDisplayName,
            Permissions = permissions
        };
    }

    private static PermissionDefinition Standard(
        string code,
        string displayName,
        string description,
        string moduleKey,
        PermissionAction action,
        int displayOrder,
        params string[] requiredPermissions)
    {
        return new PermissionDefinition
        {
            Code = code,
            DisplayName = displayName,
            Description = description,
            ModuleKey = moduleKey,
            Action = action,
            Category = PermissionCategory.Standard,
            DisplayOrder = displayOrder,
            RequiredPermissions = requiredPermissions
        };
    }

    private static PermissionDefinition Advanced(
        string code,
        string displayName,
        string description,
        string moduleKey,
        int displayOrder,
        params string[] requiredPermissions)
    {
        return new PermissionDefinition
        {
            Code = code,
            DisplayName = displayName,
            Description = description,
            ModuleKey = moduleKey,
            Action = PermissionAction.Advanced,
            Category = PermissionCategory.Advanced,
            DisplayOrder = displayOrder,
            RequiredPermissions = requiredPermissions
        };
    }

    /// <summary>Hashes ordered codes and prerequisite lists so a later catalogue or dependency change is detectable.</summary>
    private static string ComputeVersion(IReadOnlyList<PermissionDefinition> permissions)
    {
        var payload = string.Join(
            '\n',
            permissions.Select(permission =>
                permission.Code + ":" + string.Join(',', permission.RequiredPermissions)));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }

    private static void Validate(
        IReadOnlyList<PermissionModuleDefinition> modules,
        IReadOnlyList<PermissionDefinition> permissions)
    {
        var moduleKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var module in modules)
        {
            if (string.IsNullOrWhiteSpace(module.ModuleKey))
                throw new InvalidOperationException(Constants.PermissionCatalog.EmptyModuleKey);

            if (string.IsNullOrWhiteSpace(module.DisplayName))
                throw new InvalidOperationException(string.Format(Constants.PermissionCatalog.MissingModuleDisplayName, module.ModuleKey));

            if (!moduleKeys.Add(module.ModuleKey.Trim()))
                throw new InvalidOperationException(string.Format(Constants.PermissionCatalog.DuplicateModuleKey, module.ModuleKey));
        }

        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var standardCells = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var permission in permissions)
        {
            if (string.IsNullOrWhiteSpace(permission.Code))
                throw new InvalidOperationException(Constants.PermissionCatalog.EmptyPermissionCode);

            if (permission.Code.Length > Constants.PermissionCatalog.PermissionCodeMaxLength)
            {
                throw new InvalidOperationException(
                    string.Format(Constants.PermissionCatalog.PermissionCodeTooLong, permission.Code, Constants.PermissionCatalog.PermissionCodeMaxLength));
            }

            if (string.IsNullOrWhiteSpace(permission.DisplayName))
                throw new InvalidOperationException(string.Format(Constants.PermissionCatalog.MissingPermissionDisplayName, permission.Code));

            if (!moduleKeys.Contains(permission.ModuleKey))
            {
                throw new InvalidOperationException(
                    string.Format(Constants.PermissionCatalog.InvalidModuleReference, permission.Code, permission.ModuleKey));
            }

            if (!codes.Add(permission.Code.Trim()))
                throw new InvalidOperationException(string.Format(Constants.PermissionCatalog.DuplicatePermissionCode, permission.Code));

            if (permission.Category == PermissionCategory.Standard)
            {
                if (permission.Action == PermissionAction.Advanced)
                {
                    throw new InvalidOperationException(
                        string.Format(Constants.PermissionCatalog.StandardPermissionUsesAdvancedAction, permission.Code));
                }

                var cellKey = permission.ModuleKey + ":" + permission.Action;
                if (!standardCells.Add(cellKey))
                {
                    throw new InvalidOperationException(
                        string.Format(Constants.PermissionCatalog.DuplicateStandardMatrixCell, permission.ModuleKey, permission.Action));
                }
            }
            else if (permission.Action != PermissionAction.Advanced)
            {
                throw new InvalidOperationException(
                    string.Format(Constants.PermissionCatalog.AdvancedPermissionUsesStandardAction, permission.Code));
            }
        }
    }

    /// <summary>
    /// Rejects empty, duplicate, self-referencing, unregistered, or circular prerequisite definitions.
    /// </summary>
    private static void ValidateDependencies(IReadOnlyList<PermissionDefinition> permissions)
    {
        var registered = permissions.ToDictionary(
            permission => permission.Code,
            StringComparer.OrdinalIgnoreCase);

        foreach (var permission in permissions)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var required in permission.RequiredPermissions)
            {
                if (string.IsNullOrWhiteSpace(required))
                {
                    throw new InvalidOperationException(
                        string.Format(Constants.PermissionCatalog.EmptyRequiredPermission, permission.Code));
                }

                var trimmed = required.Trim();
                if (trimmed.Length > Constants.PermissionCatalog.PermissionCodeMaxLength)
                {
                    throw new InvalidOperationException(
                        string.Format(Constants.PermissionCatalog.PermissionCodeTooLong, trimmed, Constants.PermissionCatalog.PermissionCodeMaxLength));
                }
                if (string.Equals(trimmed, permission.Code, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        string.Format(Constants.PermissionCatalog.SelfReferencingDependency, permission.Code));
                }

                if (!seen.Add(trimmed))
                {
                    throw new InvalidOperationException(
                        string.Format(Constants.PermissionCatalog.DuplicateRequiredPermission, permission.Code, trimmed));
                }

                if (!registered.ContainsKey(trimmed))
                {
                    throw new InvalidOperationException(
                        string.Format(Constants.PermissionCatalog.UnregisteredRequiredPermission, permission.Code, trimmed));
                }
            }
        }

        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var path = new List<string>();

        foreach (var permission in permissions)
            DetectCycle(permission.Code, registered, visiting, visited, path);
    }

    private static void DetectCycle(
        string code,
        IReadOnlyDictionary<string, PermissionDefinition> registered,
        HashSet<string> visiting,
        HashSet<string> visited,
        List<string> path)
    {
        if (visited.Contains(code))
            return;

        if (!visiting.Add(code))
        {
            var cycleStart = path.FindIndex(item => string.Equals(item, code, StringComparison.OrdinalIgnoreCase));
            var cycle = cycleStart >= 0 ? path.Skip(cycleStart).Append(code) : path.Append(code);
            throw new InvalidOperationException(
                string.Format(Constants.PermissionCatalog.CircularDependency, string.Join(" -> ", cycle)));
        }

        path.Add(code);
        if (registered.TryGetValue(code, out var permission))
        {
            foreach (var required in permission.RequiredPermissions)
                DetectCycle(required.Trim(), registered, visiting, visited, path);
        }

        path.RemoveAt(path.Count - 1);
        visiting.Remove(code);
        visited.Add(code);
    }

    #endregion
}
