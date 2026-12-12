using System.Globalization;
using ClosedXML.Excel;

using static InsuranceSys.Domain.Constants.CustomerImport;

namespace Insurancesys.web.CustomerImport;

/// <summary>
/// Builds the customer and policy import workbook in memory from the signed-in tenant's company, country, and state lists.
/// </summary>
public static class CustomerImportTemplateBuilder
{
    #region Public Methods

    /// <summary>Returns the xlsx bytes for CustomerImportTemplate.xlsx.</summary>
    internal static byte[] Build(CustomerImportLookups lookups)
    {
        using var workbook = new XLWorkbook();
        WriteInstructions(workbook);
        var lists = WriteLists(workbook, lookups);
        var samples = CreateSampleValues(lookups);
        foreach (var sheet in CustomerImportSheetDefinitions.PolicySheets)
            WritePolicySheet(workbook, sheet, lists, samples);

        lists.Sheet.Position = workbook.Worksheets.Count;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    #endregion

    #region Private Helpers

    private static void WriteInstructions(XLWorkbook workbook)
    {
        var sheet = workbook.Worksheets.Add(InstructionsSheetName);
        var title = sheet.Cell(HeaderRowNumber, 1);
        title.Value = InstructionsTitle;
        title.Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(HeaderRowNumber);
        sheet.Column(1).Width = 120;

        for (var index = 0; index < InstructionLines.Length; index++)
        {
            var cell = sheet.Cell(index + FirstDataRowNumber, 1);
            cell.Value = InstructionLines[index];
            cell.Style.Alignment.WrapText = true;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            sheet.Row(index + FirstDataRowNumber).AdjustToContents();
        }
    }

    private static TemplateLists WriteLists(XLWorkbook workbook, CustomerImportLookups lookups)
    {
        var sheet = workbook.Worksheets.Add(ListsSheetName);
        WriteListHeader(sheet, ListColumns.CompanyName, ListHeaders.CompanyName);
        WriteListHeader(sheet, ListColumns.CountryCode, ListHeaders.CountryCode);
        WriteListHeader(sheet, ListColumns.CountryName, ListHeaders.CountryName);
        WriteListHeader(sheet, ListColumns.StateCode, ListHeaders.StateCode);
        WriteListHeader(sheet, ListColumns.StateName, ListHeaders.StateName);
        WriteListHeader(sheet, ListColumns.StateCountryCode, ListHeaders.StateCountryCode);
        WriteListHeader(sheet, ListColumns.CountryLabel, ListHeaders.CountryLabel);
        sheet.SheetView.FreezeRows(HeaderRowNumber);

        var companyCount = WriteTextColumn(sheet, ListColumns.CompanyName, lookups.CompanyNames);
        if (companyCount > 0)
            workbook.DefinedNames.Add(CompanyListName, ListRange(sheet, ListColumns.CompanyName, companyCount));

        var countries = lookups.Countries
            .Where(country => !string.IsNullOrWhiteSpace(country.Code))
            .ToList();
        var countryLabels = countries.Select(country => CodeLabel(country.Code, country.Name)).ToList();
        var countryCount = WriteTextColumn(sheet, ListColumns.CountryLabel, countryLabels);
        WriteTextColumn(sheet, ListColumns.CountryCode, countries.Select(country => country.Code.Trim()));
        WriteTextColumn(sheet, ListColumns.CountryName, countries.Select(country => country.Name.Trim()));
        if (countryCount > 0)
            workbook.DefinedNames.Add(CountryListName, ListRange(sheet, ListColumns.CountryLabel, countryCount));

        var countryCodes = countries.ToDictionary(country => country.CountryId, country => country.Code.Trim());
        var stateRows = lookups.States
            .Where(state => !string.IsNullOrWhiteSpace(state.Code) && countryCodes.ContainsKey(state.CountryId))
            .Select(state => (Code: state.Code.Trim(), Name: state.Name.Trim(), CountryCode: countryCodes[state.CountryId]))
            .ToList();
        WriteTextColumn(sheet, ListColumns.StateCode, stateRows.Select(state => state.Code));
        WriteTextColumn(sheet, ListColumns.StateName, stateRows.Select(state => state.Name));
        WriteTextColumn(sheet, ListColumns.StateCountryCode, stateRows.Select(state => state.CountryCode));

        var usedRangeNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var stateListColumn = ListColumns.StateListsStart;
        var hasStateLists = false;
        foreach (var country in countries)
        {
            if (!TryStateRangeName(country.Code, out var rangeName) || !usedRangeNames.Add(rangeName))
                continue;

            WriteListHeader(sheet, stateListColumn, country.Code.Trim());
            var labels = lookups.States
                .Where(state => state.CountryId == country.CountryId && !string.IsNullOrWhiteSpace(state.Code))
                .Select(state => CodeLabel(state.Code, state.Name))
                .ToList();
            var written = labels.Count == 0 ? 0 : WriteTextColumn(sheet, stateListColumn, labels);
            var rowCount = written == 0 ? 1 : written;
            workbook.DefinedNames.Add(rangeName, ListRange(sheet, stateListColumn, rowCount));
            hasStateLists = true;
            stateListColumn++;
        }

        sheet.Columns().AdjustToContents();
        return new TemplateLists(sheet, companyCount > 0, countryCount > 0, hasStateLists);
    }

    private static void WriteListHeader(IXLWorksheet sheet, int columnNumber, string header)
    {
        var cell = sheet.Cell(HeaderRowNumber, columnNumber);
        cell.Value = header;
        cell.Style.Font.Bold = true;
    }

    private static int WriteTextColumn(IXLWorksheet sheet, int columnNumber, IEnumerable<string> values)
    {
        var rowNumber = FirstDataRowNumber;
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
                continue;

            var cell = sheet.Cell(rowNumber, columnNumber);
            cell.Style.NumberFormat.Format = TextNumberFormat;
            cell.Value = value.Trim();
            rowNumber++;
        }

        return rowNumber - FirstDataRowNumber;
    }

    private static IXLRange ListRange(IXLWorksheet sheet, int columnNumber, int rowCount) =>
        sheet.Range(FirstDataRowNumber, columnNumber, FirstDataRowNumber + rowCount - 1, columnNumber);

    /// <summary>A country code can be a named-range suffix when it is letters, digits, and underscores.</summary>
    private static bool TryStateRangeName(string countryCode, out string rangeName)
    {
        rangeName = string.Empty;
        var code = countryCode.Trim();
        if (code.Length == 0 || code.Length > 200)
            return false;

        foreach (var character in code)
        {
            if (character is not ((>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_'))
                return false;
        }

        rangeName = StateListPrefix + code;
        return rangeName.Length <= 255;
    }

    private static string CodeLabel(string code, string name)
    {
        var trimmedCode = code.Trim();
        var trimmedName = name.Trim();
        return trimmedName.Length == 0
            ? trimmedCode
            : trimmedCode + CodeNameSeparator + trimmedName;
    }

    private static SampleValues CreateSampleValues(CustomerImportLookups lookups)
    {
        var companyName = lookups.CompanyNames.FirstOrDefault(name => !string.IsNullOrWhiteSpace(name))?.Trim();
        var country = lookups.Countries.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.Code));
        if (country is null)
            return new SampleValues(companyName, null, null);

        var countryLabel = CodeLabel(country.Code, country.Name);
        var state = lookups.States.FirstOrDefault(item =>
            item.CountryId == country.CountryId && !string.IsNullOrWhiteSpace(item.Code));
        var stateLabel = state is null ? null : CodeLabel(state.Code, state.Name);
        return new SampleValues(companyName, countryLabel, stateLabel);
    }

    private static void WritePolicySheet(
        XLWorkbook workbook,
        ImportSheetDefinition definition,
        TemplateLists lists,
        SampleValues samples)
    {
        var sheet = workbook.Worksheets.Add(definition.SheetName);
        for (var index = 0; index < definition.Columns.Count; index++)
        {
            var column = definition.Columns[index];
            var columnNumber = index + 1;
            var header = sheet.Cell(HeaderRowNumber, columnNumber);
            header.Value = column.Header;
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml(column.IsMandatory ? MandatoryHeaderFill : OptionalHeaderFill);
            sheet.Column(columnNumber).Style.NumberFormat.Format = NumberFormat(column.Kind);
            if (column.Kind == ImportColumnKind.YesNo)
                header.CreateComment().AddText(YesNoNote);
        }

        for (var sampleIndex = 0; sampleIndex < SampleRowCount; sampleIndex++)
        {
            var rowNumber = FirstDataRowNumber + sampleIndex;
            for (var index = 0; index < definition.Columns.Count; index++)
            {
                var column = definition.Columns[index];
                var text = Sample(column.Header, definition.SheetName, sampleIndex, samples);
                if (string.IsNullOrWhiteSpace(text))
                    continue;

                var cell = sheet.Cell(rowNumber, index + 1);
                WriteSampleCell(cell, column.Kind, text);
            }
        }

        sheet.SheetView.FreezeRows(HeaderRowNumber);
        sheet.Columns().AdjustToContents();
        ApplyDropdowns(sheet, definition, lists);
    }

    private static void ApplyDropdowns(IXLWorksheet sheet, ImportSheetDefinition definition, TemplateLists lists)
    {
        if (lists.HasCompanies)
            ApplyList(sheet, definition, Columns.InsurerName, "=" + CompanyListName, Messages.InsurerDropdown);
        if (lists.HasCountries)
            ApplyList(sheet, definition, Columns.CountryCode, "=" + CountryListName, Messages.CountryDropdown);
        if (!lists.HasStateLists)
            return;

        var countryColumn = CustomerImportSheetDefinitions.ColumnNumber(definition, Columns.CountryCode);
        if (countryColumn == 0)
            return;

        // The formula is stored against row 2. Excel adjusts the country cell for each row in the range.
        var countryCell = sheet.Cell(FirstDataRowNumber, countryColumn).Address.ColumnLetter
            + FirstDataRowNumber.ToString(CultureInfo.InvariantCulture);
        var formula =
            $"=INDIRECT(\"{StateListPrefix}\"&LEFT({countryCell},FIND(\"{CodeNameSeparator}\",{countryCell}&\"{CodeNameSeparator}\")-1))";
        ApplyList(sheet, definition, Columns.StateCode, formula, Messages.StateDropdown);
    }

    private static void ApplyList(
        IXLWorksheet sheet,
        ImportSheetDefinition definition,
        string header,
        string formula,
        string errorMessage)
    {
        var columnNumber = CustomerImportSheetDefinitions.ColumnNumber(definition, header);
        if (columnNumber == 0)
            return;

        var lastRow = FirstDataRowNumber + DropdownRowCount - 1;
        var validation = sheet.Range(FirstDataRowNumber, columnNumber, lastRow, columnNumber).CreateDataValidation();
        validation.List(formula, true);
        validation.IgnoreBlanks = true;
        validation.ShowErrorMessage = true;
        validation.ErrorStyle = XLErrorStyle.Stop;
        validation.ErrorTitle = Messages.DropdownErrorTitle;
        validation.ErrorMessage = errorMessage;
    }

    private static void WriteSampleCell(IXLCell cell, ImportColumnKind kind, string text)
    {
        if (kind == ImportColumnKind.Decimal
            && decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
        {
            cell.Value = amount;
            return;
        }

        if (kind == ImportColumnKind.Integer
            && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whole))
        {
            cell.Value = whole;
            return;
        }

        cell.Style.NumberFormat.Format = TextNumberFormat;
        cell.Value = text;
    }

    private static string NumberFormat(ImportColumnKind kind) => kind switch
    {
        ImportColumnKind.Decimal => DecimalNumberFormat,
        ImportColumnKind.Integer => IntegerNumberFormat,
        _ => TextNumberFormat
    };

    /// <summary>Sample cell for one header. Blank means the sample leaves that cell empty.</summary>
    private static string? Sample(string header, string sheetName, int index, SampleValues samples)
    {
        if (IsCustomerOnlySample(index) && !CustomerImportSheetDefinitions.IsCustomerColumn(header))
            return null;

        var people = People[index];
        return header switch
        {
            Columns.FirstName => people.FirstName,
            Columns.LastName => people.LastName,
            Columns.Mobile => people.Mobile,
            Columns.Email => people.Email,
            Columns.DateOfBirth => people.DateOfBirth,
            Columns.AnniversaryDate => people.AnniversaryDate,
            Columns.Gender => people.Gender,
            Columns.AddressLine1 => people.AddressLine1,
            Columns.AddressLine2 => people.AddressLine2,
            Columns.City => people.City,
            Columns.StateCode => samples.StateLabel,
            Columns.CountryCode => samples.CountryLabel,
            Columns.ZipCode => people.ZipCode,
            Columns.PolicyNumber => SamplePolicyNumber(sheetName, index),
            Columns.InsurerName => samples.CompanyName,
            Columns.PolicyStartDate => people.PolicyStartDate,
            Columns.PolicyTermYears => people.PolicyTermYears,
            Columns.GrossPremium => people.GrossPremium,
            Columns.NetPremium => people.NetPremium,
            Columns.OdPremium => people.OdPremium,
            Columns.NoClaimBonus => people.NoClaimBonus,
            Columns.Dealer => people.Dealer,
            Columns.Sm => people.Sm,
            Columns.PaymentMode => people.PaymentMode,
            Columns.TransactionReference => people.TransactionReference,
            Columns.BankName => people.BankName,
            Columns.VehicleNo => index switch { 0 => "GJ01AB1234", 1 => "MH02CD5678", _ => "KA03EF9012" },
            Columns.Make => index switch { 0 => "Maruti", 1 => "Hyundai", _ => "Tata" },
            Columns.Model => index switch { 0 => "Swift", 1 => "Creta", _ => "Nexon" },
            Columns.ChassisNo => index switch { 0 => "MCH1234567890123", 1 => "MCH2345678901234", _ => "MCH3456789012345" },
            Columns.Segment => index switch { 0 => "Hatchback", 1 => "SUV", _ => "Compact SUV" },
            Columns.Fuel => index switch { 0 => "Petrol", 1 => "Diesel", _ => FuelElectric },
            Columns.PlanType => index switch { 0 => "TP", 1 => PlanOwnDamageAlias, _ => "Comprehensive" },
            Columns.VehicleIdv => index switch { 0 => "450000.00", 1 => "950000.00", _ => "800000.50" },
            Columns.PremisesAddress => index switch { 0 => "12 Industrial Estate", 1 => "44 Market Road", _ => "8 Warehouse Lane" },
            Columns.PremisesCity => people.City,
            Columns.PremisesPinCode => people.ZipCode,
            Columns.OccupancyType => index switch { 0 => "Office", 1 => "Retail Shop", _ => sheetName == BurglarySheetName ? "Factory" : "Warehouse/Godown" },
            Columns.ConstructionClass => index switch { 0 => "Class A: RCC/Brick", 1 => "Class B: Metal/Asbestos", _ => "Kutcha/Temporary" },
            Columns.BuildingAgeYears => index switch { 0 => "8", 1 => "15", _ => "20" },
            Columns.FloorNumber => index switch { 0 => "2", 1 => "1", _ => "G" },
            Columns.HypothecationBank => index == 0 ? "Sample Bank" : null,
            Columns.PreviousLoss => index == 1 ? YesValue : "N",
            Columns.DeductibleAmount => index switch { 0 => "5000.00", 1 => "2500.00", _ => "0.00" },
            Columns.BasisOfValuation => index == 1 ? "Reinstatement Value (RIV)" : "Market Value",
            Columns.BuildingSumInsured => index switch { 0 => "2500000.00", 1 => "1800000.00", _ => "900000.00" },
            Columns.PlantMachinerySumInsured => index == 0 ? "500000.00" : null,
            Columns.StockSumInsured => index switch { 0 => "300000.00", 1 => "750000.00", _ => "400000.00" },
            Columns.FurnitureFixturesSumInsured => index switch { 0 => "150000.00", 1 => "80000.00", _ => null },
            Columns.HazardousGoods => index == 1 ? YesValue : "N",
            Columns.FireProtectionMeasures => index switch { 0 => "Smoke detectors", 1 => "Hydrants", _ => null },
            Columns.FireNoc => index == 0 ? YesValue : "N",
            Columns.DistanceToFireStationKm => index switch { 0 => "2.50", 1 => "4.00", _ => "6.50" },
            Columns.FloaterPolicy => index == 1 ? YesValue : "N",
            Columns.IncludeStfi => index is 0 or 1 ? YesValue : "N",
            Columns.IncludeEarthquake => index == 1 ? YesValue : "N",
            Columns.IncludeTerrorism => index == 2 ? YesValue : "N",
            Columns.CoverageBasis => index == 1 ? "First Loss" : "Full Value",
            Columns.FirstLossPercentage => index == 1 ? "25.00" : null,
            Columns.StockInTradeSumInsured => index switch { 0 => "300000.00", 1 => "750000.00", _ => "400000.00" },
            Columns.CashInSafeSumInsured => index switch { 0 => "50000.00", 1 => "100000.00", _ => null },
            Columns.CashInTransitSumInsured => index == 0 ? "20000.00" : null,
            Columns.PhysicalSecurityMeasures => index switch { 0 => "Grills and shutters", 1 => "Rolling shutters", _ => "Locks" },
            Columns.ElectronicSecuritySystems => index switch { 0 => "CCTV", 1 => "Alarm", _ => null },
            Columns.Guard24x7 => index == 0 ? YesValue : "N",
            Columns.SafeMakeAndModel => index == 0 ? "Godrej 12" : null,
            Columns.MaxUnoccupancyDays => index switch { 0 => "7", 1 => "15", _ => "30" },
            Columns.IncludeTheftExtension => index == 1 ? YesValue : "N",
            Columns.IncludeRsmd => index == 2 ? YesValue : "N",
            _ => null
        };
    }

    private static string SamplePolicyNumber(string sheetName, int index)
    {
        var prefix = sheetName switch
        {
            MotorVehicleSheetName => "MV",
            HealthSheetName => "HL",
            LifeSheetName => "LF",
            PersonalAccidentSheetName => "PA",
            FireSheetName => "FR",
            BurglarySheetName => "BG",
            _ => "ST"
        };
        return string.Create(CultureInfo.InvariantCulture, $"{prefix}-SAMPLE-00{index + 1}");
    }

    /// <summary>The last sample row shows a customer with no policy cells.</summary>
    private static bool IsCustomerOnlySample(int index) => index == SampleRowCount - 1;

    private static readonly SamplePerson[] People =
    [
        new("Rahul", "Shah", "9876543210", "rahul.shah@example.com", "1990-05-15", "2015-01-20", GenderMale,
            "12 MG Road", "Near Station", "Ahmedabad", "380001",
            "2024-04-01", "1", "12500.50", "11000.00", "8000.00", "500.00", "Sample Dealer", "Sample SM", "Cash", "TXN1001", "Sample Bank"),
        new("Priya", "Mehta", "9123456780", "priya.mehta@example.com", "1988-11-02", "2012-06-18", GenderFemale,
            "44 Park Street", "Flat 2", "Mumbai", "400001",
            "2024-06-15", "3", "8400.00", "8000.00", null, null, null, null, "Cheque", null, "Sample Bank"),
        new("Amit", "Desai", "8765432109", "amit.desai@example.com", "1995-03-09", null, GenderOther,
            "8 Residency Road", null, "Bengaluru", "560001",
            "2025-01-01", "5", "15000.00", null, null, null, null, null, null, null, null)
    ];

    private sealed record SamplePerson(
        string FirstName,
        string LastName,
        string Mobile,
        string Email,
        string DateOfBirth,
        string? AnniversaryDate,
        string Gender,
        string AddressLine1,
        string? AddressLine2,
        string City,
        string ZipCode,
        string PolicyStartDate,
        string PolicyTermYears,
        string GrossPremium,
        string? NetPremium,
        string? OdPremium,
        string? NoClaimBonus,
        string? Dealer,
        string? Sm,
        string? PaymentMode,
        string? TransactionReference,
        string? BankName);

    private sealed record SampleValues(string? CompanyName, string? CountryLabel, string? StateLabel);

    private sealed record TemplateLists(IXLWorksheet Sheet, bool HasCompanies, bool HasCountries, bool HasStateLists);

    #endregion
}
