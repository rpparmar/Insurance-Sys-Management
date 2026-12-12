using InsuranceSys.Domain.PolicyForms;

using static InsuranceSys.Domain.Constants.CustomerImport;

namespace Insurancesys.web.CustomerImport;

/// <summary>How a template column is formatted and read.</summary>
internal enum ImportColumnKind
{
    Text,
    Date,
    Decimal,
    Integer,
    YesNo
}

/// <summary>Which child row an imported policy writes, if any.</summary>
internal enum ImportProductKind
{
    None,
    Motor,
    Fire,
    Burglary
}

/// <summary>One header on a policy sheet.</summary>
internal sealed record ImportColumn(string Header, bool IsMandatory, ImportColumnKind Kind);

/// <summary>One policy sheet: its template key and the columns in sheet order.</summary>
internal sealed class ImportSheetDefinition
{
    public required string SheetName { get; init; }

    public required string TemplateKey { get; init; }

    public required ImportProductKind Product { get; init; }

    public required IReadOnlyList<ImportColumn> Columns { get; init; }
}

/// <summary>
/// Shared column layout for the template download and the importer.
/// </summary>
internal static class CustomerImportSheetDefinitions
{
    /// <summary>Policy sheets in template order. Instructions is not included.</summary>
    public static IReadOnlyList<ImportSheetDefinition> PolicySheets { get; } = BuildSheets();

    /// <summary>Finds a policy sheet by its tab name, ignoring case.</summary>
    public static ImportSheetDefinition? Find(string sheetName) =>
        PolicySheets.FirstOrDefault(sheet =>
            string.Equals(sheet.SheetName, sheetName, StringComparison.OrdinalIgnoreCase));

    /// <summary>True when the header is a customer field, not a policy or product field.</summary>
    public static bool IsCustomerColumn(string header) =>
        header is Columns.FirstName
            or Columns.LastName
            or Columns.Mobile
            or Columns.Email
            or Columns.DateOfBirth
            or Columns.AnniversaryDate
            or Columns.Gender
            or Columns.AddressLine1
            or Columns.AddressLine2
            or Columns.City
            or Columns.StateCode
            or Columns.CountryCode
            or Columns.ZipCode;

    /// <summary>1-based column number of a header, or 0 when the sheet does not have it.</summary>
    public static int ColumnNumber(ImportSheetDefinition definition, string header)
    {
        for (var index = 0; index < definition.Columns.Count; index++)
        {
            if (string.Equals(definition.Columns[index].Header, header, StringComparison.Ordinal))
                return index + 1;
        }

        return 0;
    }

    private static IReadOnlyList<ImportSheetDefinition> BuildSheets()
    {
        var shared = SharedColumns();
        return
        [
            Sheet(MotorVehicleSheetName, PolicyFormCatalog.MotorVehicleKey, ImportProductKind.Motor, [..shared, ..MotorColumns()]),
            Sheet(HealthSheetName, PolicyFormCatalog.HealthKey, ImportProductKind.None, shared),
            Sheet(LifeSheetName, PolicyFormCatalog.LifeKey, ImportProductKind.None, shared),
            Sheet(PersonalAccidentSheetName, PolicyFormCatalog.PersonalAccidentKey, ImportProductKind.None, shared),
            Sheet(FireSheetName, PolicyFormCatalog.FireKey, ImportProductKind.Fire, [..shared, ..FireColumns()]),
            Sheet(BurglarySheetName, PolicyFormCatalog.BurglaryKey, ImportProductKind.Burglary, [..shared, ..BurglaryColumns()]),
            Sheet(StandardSheetName, PolicyFormCatalog.StandardKey, ImportProductKind.None, shared)
        ];
    }

    private static ImportSheetDefinition Sheet(
        string sheetName,
        string templateKey,
        ImportProductKind product,
        IReadOnlyList<ImportColumn> columns) =>
        new()
        {
            SheetName = sheetName,
            TemplateKey = templateKey,
            Product = product,
            Columns = columns
        };

    private static IReadOnlyList<ImportColumn> SharedColumns() =>
    [
        ..CustomerColumns(),
        ..PolicyColumns()
    ];

    private static IReadOnlyList<ImportColumn> CustomerColumns() =>
    [
        Text(Columns.FirstName, mandatory: true),
        Text(Columns.LastName),
        Text(Columns.Mobile, mandatory: true),
        Text(Columns.Email),
        Date(Columns.DateOfBirth),
        Date(Columns.AnniversaryDate),
        Text(Columns.Gender),
        Text(Columns.AddressLine1),
        Text(Columns.AddressLine2),
        Text(Columns.City),
        Text(Columns.StateCode),
        Text(Columns.CountryCode),
        Text(Columns.ZipCode)
    ];

    private static IReadOnlyList<ImportColumn> PolicyColumns() =>
    [
        Text(Columns.PolicyNumber),
        Text(Columns.InsurerName),
        Date(Columns.PolicyStartDate),
        Whole(Columns.PolicyTermYears),
        Money(Columns.GrossPremium),
        Money(Columns.NetPremium),
        Money(Columns.OdPremium),
        Money(Columns.NoClaimBonus),
        Text(Columns.Dealer),
        Text(Columns.Sm),
        Text(Columns.PaymentMode),
        Text(Columns.TransactionReference),
        Text(Columns.BankName)
    ];

    private static IReadOnlyList<ImportColumn> MotorColumns() =>
    [
        Text(Columns.VehicleNo),
        Text(Columns.Make),
        Text(Columns.Model),
        Text(Columns.ChassisNo),
        Text(Columns.Segment),
        Text(Columns.Fuel),
        Text(Columns.PlanType),
        Money(Columns.VehicleIdv)
    ];

    private static IReadOnlyList<ImportColumn> FireColumns() =>
    [
        ..PremisesColumns(),
        Text(Columns.BasisOfValuation),
        Money(Columns.BuildingSumInsured),
        Money(Columns.PlantMachinerySumInsured),
        Money(Columns.StockSumInsured),
        Money(Columns.FurnitureFixturesSumInsured),
        YesNo(Columns.HazardousGoods),
        Text(Columns.FireProtectionMeasures),
        YesNo(Columns.FireNoc),
        Money(Columns.DistanceToFireStationKm),
        YesNo(Columns.FloaterPolicy),
        YesNo(Columns.IncludeStfi),
        YesNo(Columns.IncludeEarthquake),
        YesNo(Columns.IncludeTerrorism)
    ];

    private static IReadOnlyList<ImportColumn> BurglaryColumns() =>
    [
        ..PremisesColumns(),
        Text(Columns.CoverageBasis),
        Money(Columns.FirstLossPercentage),
        Money(Columns.StockInTradeSumInsured),
        Money(Columns.CashInSafeSumInsured),
        Money(Columns.CashInTransitSumInsured),
        Text(Columns.PhysicalSecurityMeasures),
        Text(Columns.ElectronicSecuritySystems),
        YesNo(Columns.Guard24x7),
        Text(Columns.SafeMakeAndModel),
        Whole(Columns.MaxUnoccupancyDays),
        YesNo(Columns.IncludeTheftExtension),
        YesNo(Columns.IncludeRsmd)
    ];

    private static IReadOnlyList<ImportColumn> PremisesColumns() =>
    [
        Text(Columns.PremisesAddress),
        Text(Columns.PremisesCity),
        Text(Columns.PremisesPinCode),
        Text(Columns.OccupancyType),
        Text(Columns.ConstructionClass),
        Whole(Columns.BuildingAgeYears),
        Text(Columns.FloorNumber),
        Text(Columns.HypothecationBank),
        YesNo(Columns.PreviousLoss),
        Money(Columns.DeductibleAmount)
    ];

    private static ImportColumn Text(string header, bool mandatory = false) =>
        new(header, mandatory, ImportColumnKind.Text);

    private static ImportColumn Date(string header, bool mandatory = false) =>
        new(header, mandatory, ImportColumnKind.Date);

    private static ImportColumn Money(string header, bool mandatory = false) =>
        new(header, mandatory, ImportColumnKind.Decimal);

    private static ImportColumn Whole(string header, bool mandatory = false) =>
        new(header, mandatory, ImportColumnKind.Integer);

    private static ImportColumn YesNo(string header) =>
        new(header, false, ImportColumnKind.YesNo);
}
