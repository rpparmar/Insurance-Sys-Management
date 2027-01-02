using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Insurancesys.web.Models.Enums;
using InsuranceSys.Application;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.Extensions.Logging;

using static InsuranceSys.Domain.Constants.CustomerImport;

namespace Insurancesys.web.CustomerImport;

/// <summary>
/// Reads an uploaded workbook and inserts customers and policies for the signed-in agency.
/// A row with no policy cells inserts only the customer. A matched customer is not updated.
/// An existing policy number skips the row. One row is one transaction.
/// </summary>
public sealed class CustomerWorkbookImporter
{
    #region Fields & Constants

    private static readonly Regex PhoneRegex = new(
        PhonePattern,
        RegexOptions.CultureInvariant | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(250));

    private static readonly EmailAddressAttribute EmailChecker = new();

    private readonly ICustomerService _customerService;
    private readonly IPolicyFormResolver _policyFormResolver;
    private readonly ICompanyService _companyService;
    private readonly ICountryService _countryService;
    private readonly IStateService _stateService;
    private readonly ILogger<CustomerWorkbookImporter> _logger;

    #endregion

    #region Constructor

    /// <summary>Creates the importer for one request.</summary>
    public CustomerWorkbookImporter(
        ICustomerService customerService,
        IPolicyFormResolver policyFormResolver,
        ICompanyService companyService,
        ICountryService countryService,
        IStateService stateService,
        ILogger<CustomerWorkbookImporter> logger)
    {
        _customerService = customerService;
        _policyFormResolver = policyFormResolver;
        _companyService = companyService;
        _countryService = countryService;
        _stateService = stateService;
        _logger = logger;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Imports every recognised policy sheet. File-level failure sets <see cref="CustomerImportOutcome.Success"/> false.
    /// Row failures stay in <see cref="CustomerImportOutcome.Errors"/> and processing continues.
    /// </summary>
    public async Task<CustomerImportOutcome> ImportAsync(
        Stream content,
        int? createdByUserId,
        int? agencyId,
        CustomerImportPermissions permissions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(buffer);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(
                "Customer import workbook could not be opened. ExceptionType {ExceptionType}",
                exception.GetType().Name);
            return Rejected(Messages.WorkbookUnreadable);
        }

        using (workbook)
        {
            var progress = new ImportProgress();
            foreach (var worksheet in workbook.Worksheets)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.Equals(worksheet.Name, InstructionsSheetName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(worksheet.Name, ListsSheetName, StringComparison.OrdinalIgnoreCase))
                    continue;

                var definition = CustomerImportSheetDefinitions.Find(worksheet.Name);
                if (definition is null)
                    continue;

                await ImportSheetAsync(worksheet, definition, createdByUserId, agencyId, permissions, progress, cancellationToken);
            }

            return new CustomerImportOutcome
            {
                Success = true,
                Imported = progress.Imported,
                Skipped = progress.Skipped,
                Errors = progress.Errors
            };
        }
    }

    #endregion

    #region Private Helpers

    private async Task ImportSheetAsync(
        IXLWorksheet worksheet,
        ImportSheetDefinition definition,
        int? createdByUserId,
        int? agencyId,
        CustomerImportPermissions permissions,
        ImportProgress progress,
        CancellationToken cancellationToken)
    {
        var headers = ReadHeaders(worksheet);
        if (UsesOutdatedPolicyHeaders(headers))
        {
            progress.Errors.Add(RowError(definition.SheetName, HeaderRowNumber, Messages.OutdatedTemplate));
            return;
        }

        var missing = definition.Columns.Where(column => column.IsMandatory && !headers.ContainsKey(column.Header)).ToList();
        if (missing.Count > 0)
        {
            foreach (var column in missing)
                progress.Errors.Add(RowError(definition.SheetName, HeaderRowNumber, string.Format(CultureInfo.InvariantCulture, Messages.MissingColumnFormat, column.Header)));
            return;
        }

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? HeaderRowNumber;
        int? insuranceTypeId = null;
        var typeChecked = false;

        for (var rowNumber = FirstDataRowNumber; rowNumber <= lastRow; rowNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cells = ReadRow(worksheet, definition, headers, rowNumber);
            if (cells.Values.All(string.IsNullOrWhiteSpace))
                continue;

            var hasPolicyData = HasPolicyData(definition, cells);
            if (hasPolicyData)
            {
                if (!permissions.CanImportPolicies)
                {
                    progress.Errors.Add(RowError(definition.SheetName, rowNumber, "You do not have permission to import policy rows."));
                    continue;
                }

                if (HasPremiumData(cells) && !permissions.CanEditPremium)
                {
                    progress.Errors.Add(RowError(definition.SheetName, rowNumber, "You do not have permission to import policy premium fields."));
                    continue;
                }

                if (HasPaymentData(cells) && !permissions.CanEditPayment)
                {
                    progress.Errors.Add(RowError(definition.SheetName, rowNumber, "You do not have permission to import policy payment fields."));
                    continue;
                }
            }

            var (customerError, row) = await ValidateCustomerAsync(cells, cancellationToken);
            if (customerError is not null || row is null)
            {
                progress.Errors.Add(RowError(definition.SheetName, rowNumber, customerError ?? Messages.RowSaveFailed));
                continue;
            }

            if (!hasPolicyData)
            {
                if (await _customerService.FindByMobileAndFirstNameAsync(row.Mobile, row.FirstName, agencyId, cancellationToken) is not null)
                {
                    progress.Skipped++;
                    continue;
                }

                try
                {
                    var inserted = await SaveCustomerOnlyAsync(row, createdByUserId, agencyId, cancellationToken);
                    if (inserted)
                        progress.Imported++;
                    else
                        progress.Skipped++;
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogRowFailure(definition.SheetName, rowNumber, exception);
                    progress.Errors.Add(RowError(definition.SheetName, rowNumber, Messages.RowSaveFailed));
                }

                continue;
            }

            if (!typeChecked)
            {
                insuranceTypeId = await _policyFormResolver.GetActiveInsuranceTypeIdByTemplateKeyAsync(definition.TemplateKey);
                typeChecked = true;
            }

            if (insuranceTypeId is null or <= 0)
            {
                progress.Errors.Add(RowError(
                    definition.SheetName,
                    rowNumber,
                    string.Format(CultureInfo.InvariantCulture, Messages.NoActiveInsuranceTypeFormat, definition.TemplateKey)));
                continue;
            }

            var policyError = await ValidatePolicyAsync(cells, row, cancellationToken);
            if (policyError is not null)
            {
                progress.Errors.Add(RowError(definition.SheetName, rowNumber, policyError));
                continue;
            }

            var productError = definition.Product switch
            {
                ImportProductKind.Motor => ValidateMotor(cells, row),
                ImportProductKind.Fire => ValidateFire(cells, row),
                ImportProductKind.Burglary => ValidateBurglary(cells, row),
                _ => null
            };
            if (productError is not null)
            {
                progress.Errors.Add(RowError(definition.SheetName, rowNumber, productError));
                continue;
            }

            if (await _customerService.PolicyNumberExistsAsync(row.PolicyNumber, cancellationToken))
            {
                progress.Skipped++;
                continue;
            }

            try
            {
                await SaveRowAsync(row, insuranceTypeId.Value, createdByUserId, agencyId, cancellationToken);
                progress.Imported++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRowFailure(definition.SheetName, rowNumber, exception);
                progress.Errors.Add(RowError(definition.SheetName, rowNumber, Messages.RowSaveFailed));
            }
        }
    }

    private async Task SaveRowAsync(
        ParsedImportRow row,
        int insuranceTypeId,
        int? createdByUserId,
        int? agencyId,
        CancellationToken cancellationToken)
    {
        await _customerService.ExecuteWriteTransactionAsync(async () =>
        {
            var existingCustomerId = await _customerService.FindByMobileAndFirstNameAsync(row.Mobile, row.FirstName, agencyId, cancellationToken);
            var customerId = existingCustomerId ?? await AddImportedCustomerAsync(row, createdByUserId, agencyId);

            var policyId = await _customerService.AddPolicyDetails(new PolicyDetailsEntity
            {
                CustomerID = customerId,
                InsuranceTypeID = insuranceTypeId,
                PolicyNumber = row.PolicyNumber,
                PolicyStartDate = row.PolicyStartDate,
                PolicyTermYears = row.PolicyTermYears,
                PolicyDueDate = row.PolicyStartDate.AddYears(row.PolicyTermYears).AddDays(-1),
                Company = row.CompanyId,
                GrosssPremium = row.GrossPremium,
                NetPremium = row.NetPremium,
                ODPremium = row.OdPremium,
                NCB = row.Ncb,
                Dealer = row.Dealer,
                SM = row.Sm,
                IsActive = true,
                AgencyID = agencyId
            });

            if (row.HasPayment)
            {
                await _customerService.AddPolicyPaymentDetails(new PolicyPaymentDetailsEntity
                {
                    PolicyId = policyId,
                    PaymentMode = row.PaymentMode,
                    Transactionreferance = row.TransactionReference,
                    BankName = row.BankName,
                    AgencyID = agencyId
                });
            }

            if (row.Vehicle is not null)
            {
                row.Vehicle.PolicyId = policyId;
                row.Vehicle.AgencyID = agencyId;
                await _customerService.AddVehicleDetails(row.Vehicle);
            }

            if (row.FireRisk is not null)
            {
                row.FireRisk.PolicyId = policyId;
                await _customerService.AddFirePolicyRiskDetails(row.FireRisk);
            }

            if (row.BurglaryRisk is not null)
            {
                row.BurglaryRisk.PolicyId = policyId;
                await _customerService.AddBurglaryPolicyRiskDetails(row.BurglaryRisk);
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Inserts a new customer and no policy. Returns false when the mobile and first name were saved by another row first.
    /// </summary>
    private async Task<bool> SaveCustomerOnlyAsync(
        ParsedImportRow row,
        int? createdByUserId,
        int? agencyId,
        CancellationToken cancellationToken)
    {
        var inserted = false;
        await _customerService.ExecuteWriteTransactionAsync(async () =>
        {
            var existingId = await _customerService.FindByMobileAndFirstNameAsync(row.Mobile, row.FirstName, agencyId, cancellationToken);
            if (existingId is not null)
                return;

            await AddImportedCustomerAsync(row, createdByUserId, agencyId);
            inserted = true;
        }, cancellationToken);
        return inserted;
    }

    /// <summary>Inserts the customer row and stores its encrypted id. The caller owns the transaction.</summary>
    private async Task<int> AddImportedCustomerAsync(ParsedImportRow row, int? createdByUserId, int? agencyId)
    {
        var customerId = await _customerService.AddCustomer(new CustomerEntity
        {
            FirstName = row.FirstName,
            LastName = row.LastName,
            Phone = row.Mobile,
            Email = row.Email,
            DOB = row.DateOfBirth,
            AnniversaryDate = row.AnniversaryDate,
            Gender = row.Gender,
            AddressLine1 = row.AddressLine1,
            AddressLine2 = row.AddressLine2,
            City = row.City,
            State = row.StateId,
            Country = row.CountryId,
            ZipCode = row.ZipCode,
            IsActive = true,
            SmsReminderEnabled = true,
            EmailReminderEnabled = true,
            WhatsAppReminderEnabled = false,
            CreatedByUserId = createdByUserId,
            AgencyID = agencyId
        });
        var encryptedId = Cryptography.EncryptUtf16UrlSafe(customerId.ToString(CultureInfo.InvariantCulture));
        await _customerService.UpdateEncryptedIdAsync(customerId, encryptedId);
        return customerId;
    }

    private async Task<(string? Error, ParsedImportRow? Row)> ValidateCustomerAsync(
        IReadOnlyDictionary<string, string> cells,
        CancellationToken cancellationToken)
    {
        var row = new ParsedImportRow();
        var firstName = Cell(cells, Columns.FirstName);
        if (string.IsNullOrWhiteSpace(firstName))
            return CustomerError(Messages.FirstNameRequired);
        if (Limit(Columns.FirstName, firstName.Trim(), Limits.Name) is string firstNameLength)
            return CustomerError(firstNameLength);
        row.FirstName = firstName.Trim();

        var lastName = Optional(Cell(cells, Columns.LastName));
        if (Limit(Columns.LastName, lastName, Limits.Name) is string lastNameLength)
            return CustomerError(lastNameLength);
        row.LastName = lastName;

        var mobileRaw = Cell(cells, Columns.Mobile);
        if (string.IsNullOrWhiteSpace(mobileRaw))
            return CustomerError(Messages.MobileRequired);
        var mobile = DigitsOnly(mobileRaw);
        if (!PhoneRegex.IsMatch(mobile))
            return CustomerError(Messages.MobileInvalid);
        row.Mobile = mobile;

        var email = Optional(Cell(cells, Columns.Email));
        if (Limit(Columns.Email, email, Limits.Email) is string emailLength)
            return CustomerError(emailLength);
        if (email is not null && !EmailChecker.IsValid(email))
            return CustomerError(Messages.EmailInvalid);
        row.Email = email;

        if (TryDate(Columns.DateOfBirth, Cell(cells, Columns.DateOfBirth), out var dateOfBirth) is string dateOfBirthError)
            return CustomerError(dateOfBirthError);
        row.DateOfBirth = dateOfBirth;

        if (TryDate(Columns.AnniversaryDate, Cell(cells, Columns.AnniversaryDate), out var anniversary) is string anniversaryError)
            return CustomerError(anniversaryError);
        row.AnniversaryDate = anniversary;

        var gender = Optional(Cell(cells, Columns.Gender));
        if (gender is not null)
        {
            gender = gender.ToUpperInvariant();
            if (gender is not (GenderMale or GenderFemale or GenderOther))
                return CustomerError(Messages.GenderInvalid);
        }
        row.Gender = gender;

        row.AddressLine1 = Optional(Cell(cells, Columns.AddressLine1));
        if (Limit(Columns.AddressLine1, row.AddressLine1, Limits.Address) is string address1Length)
            return CustomerError(address1Length);
        row.AddressLine2 = Optional(Cell(cells, Columns.AddressLine2));
        if (Limit(Columns.AddressLine2, row.AddressLine2, Limits.Address) is string address2Length)
            return CustomerError(address2Length);
        row.City = Optional(Cell(cells, Columns.City));
        if (Limit(Columns.City, row.City, Limits.City) is string cityLength)
            return CustomerError(cityLength);
        row.ZipCode = Optional(Cell(cells, Columns.ZipCode));
        if (Limit(Columns.ZipCode, row.ZipCode, Limits.ZipCode) is string zipLength)
            return CustomerError(zipLength);

        var countryCode = MasterCode(Optional(Cell(cells, Columns.CountryCode)));
        var stateCode = MasterCode(Optional(Cell(cells, Columns.StateCode)));
        if (stateCode is not null && countryCode is null)
            return CustomerError(Messages.StateNeedsCountry);

        if (countryCode is not null)
        {
            var countryId = await _countryService.FindActiveByCodeAsync(countryCode, cancellationToken);
            if (countryId is null)
                return CustomerError(string.Format(CultureInfo.InvariantCulture, Messages.CountryNotFoundFormat, countryCode));
            row.CountryId = countryId.Value.ToString(CultureInfo.InvariantCulture);

            if (stateCode is not null)
            {
                var stateId = await _stateService.FindActiveByCodeAsync(countryId.Value, stateCode, cancellationToken);
                if (stateId is null)
                    return CustomerError(string.Format(CultureInfo.InvariantCulture, Messages.StateNotFoundFormat, stateCode));
                row.StateId = stateId.Value.ToString(CultureInfo.InvariantCulture);
            }
        }

        return (null, row);
    }

    private async Task<string?> ValidatePolicyAsync(
        IReadOnlyDictionary<string, string> cells,
        ParsedImportRow row,
        CancellationToken cancellationToken)
    {
        var policyNumber = Optional(Cell(cells, Columns.PolicyNumber));
        if (policyNumber is null)
            return Messages.PolicyNumberRequired;
        if (Limit(Columns.PolicyNumber, policyNumber, Limits.PolicyNumber) is string policyNumberLength)
            return policyNumberLength;
        row.PolicyNumber = policyNumber;

        var insurer = Optional(Cell(cells, Columns.InsurerName));
        if (insurer is null)
            return Messages.InsurerRequired;
        var companyId = await _companyService.FindActiveIdByNameAsync(insurer, cancellationToken);
        if (companyId is null)
            return string.Format(CultureInfo.InvariantCulture, Messages.InsurerNotFoundFormat, insurer);
        row.CompanyId = companyId.Value;

        var startRaw = Cell(cells, Columns.PolicyStartDate);
        if (string.IsNullOrWhiteSpace(startRaw))
            return Messages.StartDateRequired;
        if (!TryExactDate(startRaw, out var startDate))
            return Messages.StartDateInvalid;
        row.PolicyStartDate = startDate;

        if (!int.TryParse(Cell(cells, Columns.PolicyTermYears).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var term)
            || term < MinPolicyTermYears
            || term > MaxPolicyTermYears)
            return Messages.TermInvalid;
        row.PolicyTermYears = term;

        if (!decimal.TryParse(Cell(cells, Columns.GrossPremium).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var gross)
            || gross < MinGrossPremium)
            return Messages.GrossPremiumInvalid;
        row.GrossPremium = gross;

        if (TryOptionalDecimal(Columns.NetPremium, Cell(cells, Columns.NetPremium), out var net) is string netError)
            return netError;
        row.NetPremium = net;
        if (TryOptionalDecimal(Columns.OdPremium, Cell(cells, Columns.OdPremium), out var od) is string odError)
            return odError;
        row.OdPremium = od;
        if (TryOptionalDecimal(Columns.NoClaimBonus, Cell(cells, Columns.NoClaimBonus), out var ncb) is string ncbError)
            return ncbError;
        row.Ncb = ncb;

        row.Dealer = Optional(Cell(cells, Columns.Dealer));
        if (Limit(Columns.Dealer, row.Dealer, Limits.Dealer) is string dealerLength)
            return dealerLength;
        row.Sm = Optional(Cell(cells, Columns.Sm));
        if (Limit(Columns.Sm, row.Sm, Limits.Sm) is string smLength)
            return smLength;
        row.PaymentMode = Optional(Cell(cells, Columns.PaymentMode));
        if (Limit(Columns.PaymentMode, row.PaymentMode, Limits.PaymentMode) is string paymentLength)
            return paymentLength;
        row.TransactionReference = Optional(Cell(cells, Columns.TransactionReference));
        if (Limit(Columns.TransactionReference, row.TransactionReference, Limits.TransactionReference) is string transactionLength)
            return transactionLength;
        row.BankName = Optional(Cell(cells, Columns.BankName));
        if (Limit(Columns.BankName, row.BankName, Limits.BankName) is string bankLength)
            return bankLength;

        return null;
    }

    private static string? ValidateMotor(IReadOnlyDictionary<string, string> cells, ParsedImportRow row)
    {
        var vehicleNo = Optional(Cell(cells, Columns.VehicleNo));
        if (Limit(Columns.VehicleNo, vehicleNo, Limits.VehicleNo) is string vehicleNoLength)
            return vehicleNoLength;
        var make = Optional(Cell(cells, Columns.Make));
        if (Limit(Columns.Make, make, Limits.VehicleName) is string makeLength)
            return makeLength;
        var model = Optional(Cell(cells, Columns.Model));
        if (Limit(Columns.Model, model, Limits.VehicleName) is string modelLength)
            return modelLength;
        var chassis = Optional(Cell(cells, Columns.ChassisNo));
        if (Limit(Columns.ChassisNo, chassis, Limits.VehicleName) is string chassisLength)
            return chassisLength;
        var segment = Optional(Cell(cells, Columns.Segment));
        if (Limit(Columns.Segment, segment, Limits.Segment) is string segmentLength)
            return segmentLength;

        var fuelRaw = Cell(cells, Columns.Fuel);
        var fuel = string.Empty;
        if (!string.IsNullOrWhiteSpace(fuelRaw))
        {
            if (Limit(Columns.Fuel, fuelRaw.Trim(), Limits.Fuel) is string fuelLength)
                return fuelLength;
            if (!CustomerImportCodeMap.TryMapFuel(fuelRaw, out fuel))
                return Coded(Columns.Fuel, fuelRaw);
        }

        var planRaw = Cell(cells, Columns.PlanType);
        var plan = string.Empty;
        if (!string.IsNullOrWhiteSpace(planRaw))
        {
            if (Limit(Columns.PlanType, planRaw.Trim(), Limits.PlanType) is string planLength)
                return planLength;
            if (!CustomerImportCodeMap.TryMapPlanType(planRaw, out plan))
                return Coded(Columns.PlanType, planRaw);
        }

        if (TryOptionalDecimal(Columns.VehicleIdv, Cell(cells, Columns.VehicleIdv), out var idv) is string idvError)
            return idvError;

        row.Vehicle = new PolicyVehicleDetailsEntity
        {
            Vehicleno = vehicleNo,
            Make = make,
            VehicleModel = model,
            Chassiseno = chassis,
            Segment = segment,
            Fuel = string.IsNullOrEmpty(fuel) ? null : fuel,
            PlanType = plan,
            VehicleIDV = idv
        };
        return null;
    }

    private static string? ValidateFire(IReadOnlyDictionary<string, string> cells, ParsedImportRow row)
    {
        if (ReadPremises(cells, out var premises) is string premisesError)
            return premisesError;
        if (TryCode<FireBasisOfValuationCode>(Columns.BasisOfValuation, Cell(cells, Columns.BasisOfValuation), out var valuation) is string valuationError)
            return valuationError;
        if (TryOptionalDecimal(Columns.BuildingSumInsured, Cell(cells, Columns.BuildingSumInsured), out var building) is string buildingError)
            return buildingError;
        if (TryOptionalDecimal(Columns.PlantMachinerySumInsured, Cell(cells, Columns.PlantMachinerySumInsured), out var plant) is string plantError)
            return plantError;
        if (TryOptionalDecimal(Columns.StockSumInsured, Cell(cells, Columns.StockSumInsured), out var stock) is string stockError)
            return stockError;
        if (TryOptionalDecimal(Columns.FurnitureFixturesSumInsured, Cell(cells, Columns.FurnitureFixturesSumInsured), out var furniture) is string furnitureError)
            return furnitureError;

        var protection = Optional(Cell(cells, Columns.FireProtectionMeasures));
        if (Limit(Columns.FireProtectionMeasures, protection, Limits.FireProtectionMeasures) is string protectionLength)
            return protectionLength;
        if (TryBoundedDecimal(Columns.DistanceToFireStationKm, Cell(cells, Columns.DistanceToFireStationKm), out var distance) is string distanceError)
            return distanceError;

        row.FireRisk = new FirePolicyRiskDetailsEntity
        {
            PremisesAddress = premises.Address,
            PremisesCity = premises.City,
            PremisesPinCode = premises.PinCode,
            OccupancyType = premises.Occupancy,
            ConstructionClass = premises.Construction,
            BuildingAgeYears = premises.BuildingAgeYears,
            FloorNumber = premises.FloorNumber,
            HypothecationBank = premises.HypothecationBank,
            PreviousLossHistory = premises.PreviousLoss,
            DeductibleAmount = premises.DeductibleAmount,
            BasisOfValuation = valuation,
            BuildingSumInsured = building,
            PlantMachinerySumInsured = plant,
            StockSumInsured = stock,
            FurnitureFixturesSumInsured = furniture,
            HasHazardousGoods = IsYes(Cell(cells, Columns.HazardousGoods)),
            FireProtectionMeasures = protection,
            HasValidFireNOC = IsYes(Cell(cells, Columns.FireNoc)),
            DistanceToFireStationKm = distance,
            IsFloaterPolicy = IsYes(Cell(cells, Columns.FloaterPolicy)),
            IncludeSTFI = IsYes(Cell(cells, Columns.IncludeStfi)),
            IncludeEarthquake = IsYes(Cell(cells, Columns.IncludeEarthquake)),
            IncludeTerrorism = IsYes(Cell(cells, Columns.IncludeTerrorism))
        };
        return null;
    }

    private static string? ValidateBurglary(IReadOnlyDictionary<string, string> cells, ParsedImportRow row)
    {
        if (ReadPremises(cells, out var premises) is string premisesError)
            return premisesError;
        if (TryCode<BurglaryCoverageBasisCode>(Columns.CoverageBasis, Cell(cells, Columns.CoverageBasis), out var coverage) is string coverageError)
            return coverageError;
        if (TryBoundedDecimal(Columns.FirstLossPercentage, Cell(cells, Columns.FirstLossPercentage), out var firstLoss) is string firstLossError)
            return firstLossError;
        if (TryOptionalDecimal(Columns.StockInTradeSumInsured, Cell(cells, Columns.StockInTradeSumInsured), out var stock) is string stockError)
            return stockError;
        if (TryOptionalDecimal(Columns.CashInSafeSumInsured, Cell(cells, Columns.CashInSafeSumInsured), out var cashSafe) is string cashSafeError)
            return cashSafeError;
        if (TryOptionalDecimal(Columns.CashInTransitSumInsured, Cell(cells, Columns.CashInTransitSumInsured), out var cashTransit) is string cashTransitError)
            return cashTransitError;

        var physical = Optional(Cell(cells, Columns.PhysicalSecurityMeasures)) ?? string.Empty;
        if (Limit(Columns.PhysicalSecurityMeasures, physical, Limits.PhysicalSecurityMeasures) is string physicalLength)
            return physicalLength;
        var electronic = Optional(Cell(cells, Columns.ElectronicSecuritySystems));
        if (Limit(Columns.ElectronicSecuritySystems, electronic, Limits.ElectronicSecuritySystems) is string electronicLength)
            return electronicLength;
        var safe = Optional(Cell(cells, Columns.SafeMakeAndModel));
        if (Limit(Columns.SafeMakeAndModel, safe, Limits.SafeMakeAndModel) is string safeLength)
            return safeLength;
        if (TryWhole(Columns.MaxUnoccupancyDays, Cell(cells, Columns.MaxUnoccupancyDays), out var unoccupied) is string unoccupiedError)
            return unoccupiedError;

        row.BurglaryRisk = new BurglaryPolicyRiskDetailsEntity
        {
            PremisesAddress = premises.Address,
            PremisesCity = premises.City,
            PremisesPinCode = premises.PinCode,
            OccupancyType = premises.Occupancy,
            ConstructionClass = premises.Construction,
            BuildingAgeYears = premises.BuildingAgeYears,
            FloorNumber = premises.FloorNumber,
            HypothecationBank = premises.HypothecationBank,
            PreviousLossHistory = premises.PreviousLoss,
            DeductibleAmount = premises.DeductibleAmount,
            CoverageBasis = coverage,
            FirstLossPercentage = firstLoss,
            StockInTradeSumInsured = stock,
            CashInSafeSumInsured = cashSafe,
            CashInTransitSumInsured = cashTransit,
            PhysicalSecurityMeasures = physical,
            ElectronicSecuritySystems = electronic,
            Has24x7SecurityGuard = IsYes(Cell(cells, Columns.Guard24x7)),
            SafeMakeAndModel = safe,
            MaxUnoccupancyDays = unoccupied ?? 0,
            IncludeTheftExtension = IsYes(Cell(cells, Columns.IncludeTheftExtension)),
            IncludeRSMD = IsYes(Cell(cells, Columns.IncludeRsmd))
        };
        return null;
    }

    private static string? ReadPremises(IReadOnlyDictionary<string, string> cells, out PremisesValues premises)
    {
        premises = default;
        var address = Optional(Cell(cells, Columns.PremisesAddress)) ?? string.Empty;
        if (Limit(Columns.PremisesAddress, address, Limits.PremisesAddress) is string addressLength)
            return addressLength;
        var city = Optional(Cell(cells, Columns.PremisesCity)) ?? string.Empty;
        if (Limit(Columns.PremisesCity, city, Limits.PremisesCity) is string cityLength)
            return cityLength;
        var pin = Optional(Cell(cells, Columns.PremisesPinCode)) ?? string.Empty;
        if (Limit(Columns.PremisesPinCode, pin, Limits.PremisesPinCode) is string pinLength)
            return pinLength;
        if (TryCode<FireBurglaryOccupancyTypeCode>(Columns.OccupancyType, Cell(cells, Columns.OccupancyType), out var occupancy) is string occupancyError)
            return occupancyError;
        if (TryCode<FireBurglaryConstructionClassCode>(Columns.ConstructionClass, Cell(cells, Columns.ConstructionClass), out var construction) is string constructionError)
            return constructionError;
        if (TryWhole(Columns.BuildingAgeYears, Cell(cells, Columns.BuildingAgeYears), out var age) is string ageError)
            return ageError;
        var floor = Optional(Cell(cells, Columns.FloorNumber));
        if (Limit(Columns.FloorNumber, floor, Limits.FloorNumber) is string floorLength)
            return floorLength;
        var bank = Optional(Cell(cells, Columns.HypothecationBank));
        if (Limit(Columns.HypothecationBank, bank, Limits.HypothecationBank) is string bankLength)
            return bankLength;
        if (TryOptionalDecimal(Columns.DeductibleAmount, Cell(cells, Columns.DeductibleAmount), out var deductible) is string deductibleError)
            return deductibleError;

        premises = new PremisesValues(
            address,
            city,
            pin,
            occupancy,
            construction,
            age,
            floor,
            bank,
            IsYes(Cell(cells, Columns.PreviousLoss)),
            deductible ?? 0m);
        return null;
    }

    private static Dictionary<string, int> ReadHeaders(IXLWorksheet worksheet)
    {
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        for (var column = 1; column <= lastColumn; column++)
        {
            var header = ReadCell(worksheet.Cell(HeaderRowNumber, column));
            if (header.Length == 0 || headers.ContainsKey(header))
                continue;
            headers[header] = column;
        }

        return headers;
    }

    private static Dictionary<string, string> ReadRow(
        IXLWorksheet worksheet,
        ImportSheetDefinition definition,
        IReadOnlyDictionary<string, int> headers,
        int rowNumber)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in definition.Columns)
        {
            values[column.Header] = headers.TryGetValue(column.Header, out var columnNumber)
                ? ReadCell(worksheet.Cell(rowNumber, columnNumber))
                : string.Empty;
        }

        return values;
    }

    private static string ReadCell(IXLCell cell)
    {
        if (cell.IsEmpty())
            return string.Empty;

        var value = cell.Value;
        if (value.IsBlank)
            return string.Empty;
        if (value.IsDateTime)
            return value.GetDateTime().ToString(DateFormat, CultureInfo.InvariantCulture);
        if (value.IsNumber)
            return FormatNumber(value.GetNumber());
        if (value.IsBoolean)
            return value.GetBoolean() ? YesValue : "N";
        if (value.IsText)
            return value.GetText().Trim();

        return value.ToString()?.Trim() ?? string.Empty;
    }

    private static string FormatNumber(double number)
    {
        if (double.IsNaN(number) || double.IsInfinity(number))
            return string.Empty;

        var rounded = Math.Round(number, 2, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded - Math.Truncate(rounded)) < 0.0000001d)
            return Math.Truncate(rounded).ToString("0", CultureInfo.InvariantCulture);

        return rounded.ToString("0.00", CultureInfo.InvariantCulture);
    }

    private static bool HasPolicyData(ImportSheetDefinition definition, IReadOnlyDictionary<string, string> cells)
    {
        foreach (var column in definition.Columns)
        {
            if (CustomerImportSheetDefinitions.IsCustomerColumn(column.Header))
                continue;
            if (!string.IsNullOrWhiteSpace(Cell(cells, column.Header)))
                return true;
        }

        return false;
    }

    private static bool HasPremiumData(IReadOnlyDictionary<string, string> cells) =>
        !string.IsNullOrWhiteSpace(Cell(cells, Columns.GrossPremium))
        || !string.IsNullOrWhiteSpace(Cell(cells, Columns.NetPremium))
        || !string.IsNullOrWhiteSpace(Cell(cells, Columns.OdPremium))
        || !string.IsNullOrWhiteSpace(Cell(cells, Columns.NoClaimBonus));

    private static bool HasPaymentData(IReadOnlyDictionary<string, string> cells) =>
        !string.IsNullOrWhiteSpace(Cell(cells, Columns.PaymentMode))
        || !string.IsNullOrWhiteSpace(Cell(cells, Columns.TransactionReference))
        || !string.IsNullOrWhiteSpace(Cell(cells, Columns.BankName));

    /// <summary>Uses the code before " - " when the cell is a dropdown label, otherwise the whole cell.</summary>
    private static string? MasterCode(string? value)
    {
        if (value is null)
            return null;

        var separatorAt = value.IndexOf(CodeNameSeparator, StringComparison.Ordinal);
        var code = separatorAt >= 0 ? value[..separatorAt] : value;
        code = code.Trim();
        return code.Length == 0 ? null : code;
    }

    private static bool UsesOutdatedPolicyHeaders(IReadOnlyDictionary<string, int> headers) =>
        headers.ContainsKey(LegacyHeader(Columns.PolicyNumber))
        || headers.ContainsKey(LegacyHeader(Columns.InsurerName))
        || headers.ContainsKey(LegacyHeader(Columns.PolicyStartDate))
        || headers.ContainsKey(LegacyHeader(Columns.PolicyTermYears))
        || headers.ContainsKey(LegacyHeader(Columns.GrossPremium));

    private static string LegacyHeader(string header) => header + " *";

    private static (string Error, ParsedImportRow? Row) CustomerError(string message) => (message, null);

    private void LogRowFailure(string sheetName, int rowNumber, Exception exception) =>
        _logger.LogError(
            "Customer import row was rolled back. Sheet {SheetName} Row {RowNumber} ExceptionType {ExceptionType}",
            sheetName,
            rowNumber,
            exception.GetType().Name);

    private static string Cell(IReadOnlyDictionary<string, string> cells, string header) =>
        cells.TryGetValue(header, out var value) ? value : string.Empty;

    private static string? Optional(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Limit(string header, string? value, int max)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= max)
            return null;

        return string.Format(CultureInfo.InvariantCulture, Messages.TooLongFormat, Label(header), max);
    }

    private static string Label(string header) =>
        header.EndsWith(" *", StringComparison.Ordinal) ? header[..^2] : header;

    private static string? TryDate(string header, string raw, out DateTime? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        if (!TryExactDate(raw, out var parsed))
            return string.Format(CultureInfo.InvariantCulture, Messages.DateInvalidFormat, Label(header));

        date = parsed;
        return null;
    }

    private static bool TryExactDate(string raw, out DateTime date) =>
        DateTime.TryParseExact(raw.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string? TryOptionalDecimal(string header, string raw, out decimal? amount)
    {
        amount = null;
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        if (!decimal.TryParse(raw.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) || parsed < 0m)
            return string.Format(CultureInfo.InvariantCulture, Messages.NonNegativeDecimalFormat, Label(header));

        amount = parsed;
        return null;
    }

    private static string? TryBoundedDecimal(string header, string raw, out decimal? amount)
    {
        if (TryOptionalDecimal(header, raw, out amount) is string error)
            return error;
        if (amount > MaxShortDecimal)
            return string.Format(CultureInfo.InvariantCulture, Messages.BoundedDecimalFormat, Label(header));

        return null;
    }

    private static string? TryWhole(string header, string raw, out int? number)
    {
        number = null;
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed < 0)
            return string.Format(CultureInfo.InvariantCulture, Messages.WholeNumberFormat, Label(header));

        number = parsed;
        return null;
    }

    private static string? TryCode<TEnum>(string header, string raw, out string stored) where TEnum : struct, Enum
    {
        stored = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        if (!CustomerImportCodeMap.TryMap<TEnum>(raw, out stored))
            return Coded(header, raw);

        return null;
    }

    private static string Coded(string header, string raw) =>
        string.Format(CultureInfo.InvariantCulture, Messages.CodedValueFormat, Label(header), raw.Trim());

    private static bool IsYes(string raw) =>
        string.Equals(raw.Trim(), YesValue, StringComparison.OrdinalIgnoreCase);

    private static string RowError(string sheet, int row, string reason) =>
        string.Format(CultureInfo.InvariantCulture, Messages.RowErrorFormat, sheet, row, reason);

    private static CustomerImportOutcome Rejected(string message) =>
        new()
        {
            Success = false,
            Errors = [message]
        };

    private sealed class ImportProgress
    {
        public int Imported { get; set; }

        public int Skipped { get; set; }

        public List<string> Errors { get; } = [];
    }

    private sealed class ParsedImportRow
    {
        public string FirstName { get; set; } = string.Empty;

        public string? LastName { get; set; }

        public string Mobile { get; set; } = string.Empty;

        public string? Email { get; set; }

        public DateTime? DateOfBirth { get; set; }

        public DateTime? AnniversaryDate { get; set; }

        public string? Gender { get; set; }

        public string? AddressLine1 { get; set; }

        public string? AddressLine2 { get; set; }

        public string? City { get; set; }

        public string? StateId { get; set; }

        public string? CountryId { get; set; }

        public string? ZipCode { get; set; }

        public string PolicyNumber { get; set; } = string.Empty;

        public int CompanyId { get; set; }

        public DateTime PolicyStartDate { get; set; }

        public int PolicyTermYears { get; set; }

        public decimal GrossPremium { get; set; }

        public decimal? NetPremium { get; set; }

        public decimal? OdPremium { get; set; }

        public decimal? Ncb { get; set; }

        public string? Dealer { get; set; }

        public string? Sm { get; set; }

        public string? PaymentMode { get; set; }

        public string? TransactionReference { get; set; }

        public string? BankName { get; set; }

        public bool HasPayment =>
            !string.IsNullOrWhiteSpace(PaymentMode)
            || !string.IsNullOrWhiteSpace(TransactionReference)
            || !string.IsNullOrWhiteSpace(BankName);

        public PolicyVehicleDetailsEntity? Vehicle { get; set; }

        public FirePolicyRiskDetailsEntity? FireRisk { get; set; }

        public BurglaryPolicyRiskDetailsEntity? BurglaryRisk { get; set; }
    }

    private readonly record struct PremisesValues(
        string Address,
        string City,
        string PinCode,
        string Occupancy,
        string Construction,
        int? BuildingAgeYears,
        string? FloorNumber,
        string? HypothecationBank,
        bool PreviousLoss,
        decimal DeductibleAmount);

    #endregion
}
