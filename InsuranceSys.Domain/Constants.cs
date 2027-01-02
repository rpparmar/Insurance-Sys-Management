using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Domain
{
    public static class Constants
    {
        public static class SuccessMessages
        {
            public const string MsgUpdateSuccess = "Record updated successfully";
            public const string MsgInsertSuccess = "Record saved successfully";
            public const string MsgPasswordChanged = "Password changed successfully";
        }
        public static class ErrorMessages
        {
            public const string MsgUpdateFailure = "Record not updated,something went wrong";
            public const string MsgInsertFailure = "Record not saved,something went wrong";
            public const string MsgSpecializedTemplateInUse = "The {0} form is already assigned to '{1}'. Deactivate that type or choose a different form template.";
            public const string MsgCurrentPasswordIncorrect = "Current password is incorrect";
            public const string MsgPasswordChangeFailed = "Unable to update password. Please sign in again.";
            public const string MsgNewPasswordSameAsOld = "New password must be different from the current password";
        }

        /// <summary>
        /// Messages and labels for mapping a customer or a lead to an AgencyUsers.UserId.
        /// </summary>
        public static class SubUserMapping
        {
            /// <summary>Shown when a posted sub user is not an active sub user of this agency.</summary>
            public const string SelectFromAgency = "Select a sub user from this agency.";

            /// <summary>Appended when the stored sub user is inactive or deleted.</summary>
            public const string InactiveLabelSuffix = " (Inactive)";
        }

        /// <summary>
        /// Messages and limits for creating a customer directly from a lead.
        /// </summary>
        public static class LeadConversion
        {
            /// <summary>Shown when the lead id does not match a live lead.</summary>
            public const string LeadNotFound = "Lead not found.";

            /// <summary>Shown when a non-deleted customer is already linked to the lead.</summary>
            public const string AlreadyCustomer = "This lead is already a customer.";

            /// <summary>Shown after the customer row is created.</summary>
            public const string Converted = "Lead converted to a customer.";

            /// <summary>Shown when conversion cannot be completed.</summary>
            public const string Failed = "Conversion failed. Please try again.";

            /// <summary>Ten-digit mobile numbers accepted on CustomersInfo.Phone.</summary>
            public const string MobilePhonePattern = @"^[6-9][0-9]{9}$";

            /// <summary>CustomersInfo address line length. A longer lead address continues on the second line.</summary>
            public const int AddressLineLength = 250;
        }
        public static class AlertMessages
        {
            public const string MsgNoRecords = "No such record exists";
            public const string MsgActivateRecords = "Are you sure want to active this reord?";
            public const string MsgDeActivateRecords = "Are you sure want to inactive this record?";
        }
        public static class Common
        {
            public const int DefaultPageSize = 10;
        }
        /// <summary>
        /// Limits and header names for the agency email and SMS gateway.
        /// </summary>
        public static class CommunicationSettings
        {
            /// <summary>SMTP timeout used when the agency has not saved one.</summary>
            public const int DefaultEmailTimeoutSeconds = 30;

            /// <summary>HTTP timeout for one SMS gateway test call.</summary>
            public const int SmsHttpTimeoutSeconds = 30;

            /// <summary>Header that carries the decrypted SMS API key on the gateway POST.</summary>
            public const string SmsApiKeyHeaderName = "X-Api-Key";

            /// <summary>Named HttpClient used by every messaging adapter.</summary>
            public const string MessagingHttpClientName = "MessagingGateway";

            /// <summary>Stable key for the existing JSON SMS gateway.</summary>
            public const string GenericProviderKey = "generic";

            /// <summary>Stable key for MSG91.</summary>
            public const string Msg91ProviderKey = "msg91";

            /// <summary>Stable key for Fast2SMS.</summary>
            public const string Fast2SmsProviderKey = "fast2sms";

            /// <summary>Placeholder shown when a secret is already stored.</summary>
            public const string SavedSecretPlaceholder = "saved";

            /// <summary>Default country code prepended for providers that need an international number.</summary>
            public const string DefaultCountryCode = "91";
        }

        /// <summary>
        /// Messages for agency gateway save and settings-test sends.
        /// </summary>
        public static class CommunicationMessages
        {
            /// <summary>Shown after SMTP fields are stored.</summary>
            public const string EmailSettingsSaved = "Email settings saved.";

            /// <summary>Shown after SMS fields are stored.</summary>
            public const string SmsSettingsSaved = "SMS settings saved.";

            /// <summary>Subject of the settings test email.</summary>
            public const string SettingsTestEmailSubject = "Settings test";

            /// <summary>Plain body of the settings test email.</summary>
            public const string SettingsTestEmailBody = "This is a settings test message from your agency email configuration.";

            /// <summary>Shown when the settings test email is accepted by the SMTP server.</summary>
            public const string SettingsTestEmailSent = "Test email sent.";

            /// <summary>Plain body of the settings test SMS.</summary>
            public const string SettingsTestSmsBody = "This is a settings test message from your agency SMS configuration.";

            /// <summary>Shown when the SMS gateway accepts the settings test.</summary>
            public const string SettingsTestSmsSent = "Test SMS sent.";

            /// <summary>Shown when saved SMTP settings cannot be used.</summary>
            public const string EmailNotConfigured = "Email is not configured.";

            /// <summary>Shown when the SMTP server rejects or cannot complete the test.</summary>
            public const string EmailSendFailed = "The test email could not be sent.";

            /// <summary>Shown when SMS is turned off or the gateway address is empty.</summary>
            public const string SmsNotConfigured = "SMS is not configured.";

            /// <summary>Shown when the gateway address is not an allowed public HTTPS URL.</summary>
            public const string SmsGatewayNotAllowed = "SMS gateway address is not allowed.";

            /// <summary>Shown when the SMS gateway rejects or cannot complete the test.</summary>
            public const string SmsSendFailed = "The test SMS could not be sent.";

            /// <summary>Shown after WhatsApp fields are stored.</summary>
            public const string WhatsAppSettingsSaved = "WhatsApp settings saved.";

            /// <summary>Shown after a message template is stored.</summary>
            public const string MessageTemplateSaved = "Message template saved.";

            /// <summary>Shown after automatic reminder sending is stored.</summary>
            public const string AutoSendSettingsSaved = "Automatic reminder settings saved.";

            /// <summary>Shown when WhatsApp is turned off or the provider is empty.</summary>
            public const string WhatsAppNotConfigured = "WhatsApp is not configured.";

            /// <summary>Shown when the WhatsApp provider rejects or cannot complete the test.</summary>
            public const string WhatsAppSendFailed = "The test WhatsApp message could not be sent.";

            /// <summary>Shown when the WhatsApp gateway accepts the settings test.</summary>
            public const string SettingsTestWhatsAppSent = "Test WhatsApp message sent.";

            /// <summary>Plain body used only when a generic SMS test has no template.</summary>
            public const string SettingsTestWhatsAppBody = "This is a settings test message from your agency WhatsApp configuration.";

            /// <summary>Shown when the provider key is not registered.</summary>
            public const string UnknownProvider = "The selected messaging provider is not available.";

            /// <summary>Shown when the provider does not support the requested channel.</summary>
            public const string ProviderChannelUnsupported = "The selected provider does not support this channel.";

            /// <summary>Shown when a DLT or WhatsApp send has no approved template id.</summary>
            public const string ProviderTemplateRequired = "An approved template is required for this provider.";

            /// <summary>Shown when WhatsApp has no active template for the occasion.</summary>
            public const string WhatsAppTemplateMissing = "No approved WhatsApp template is set for this occasion.";

            /// <summary>Shown when a template body uses a token that is not on the whitelist.</summary>
            public const string TemplateTokenNotAllowed = "The template uses a token that is not allowed.";

            /// <summary>Shown when VariableOrder does not match the tokens in the body.</summary>
            public const string TemplateVariableOrderMismatch = "Variable order must list exactly the tokens used in the template.";

            /// <summary>Shown when a required provider field is missing.</summary>
            public const string ProviderFieldRequired = "A required provider field is missing.";
        }

        public static class ScriptMessages
        {
            public const string MsgStatusChangeSuccess = "Status changed successfully";
            public const string MsgDeleteSuccess = "Deleted Successfully!";
            public const string MsgActivateRecords = "Are you sure want to active this reord?";
            public const string MsgDeActivateRecords = "Are you sure want to inactive this record?";
            public const string MsgDeleteConfirmation = "Are you sure want to delete this {0} permanently?";
            public const string MsgDeleteConscent = "You will not be able to revert this!";
            public const string CancelBtnTitle = "Cancel";
            public const string CancelBtnInnerText = "Yes, delete it!";
        }

        /// <summary>
        /// Workbook labels, limits, and messages for the AgencyAdmin customer and policy import.
        /// </summary>
        public static class CustomerImport
        {
            /// <summary>Download file name.</summary>
            public const string FileName = "CustomerImportTemplate.xlsx";

            /// <summary>Content type for an xlsx workbook.</summary>
            public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

            /// <summary>Extensions the import accepts.</summary>
            public static readonly string[] AllowedExtensions = [".xls", ".xlsx"];

            /// <summary>Largest workbook the import will read.</summary>
            public const int MaxFileSizeMegabytes = 5;

            /// <summary>Largest workbook size in bytes.</summary>
            public const long MaxFileBytes = MaxFileSizeMegabytes * 1024L * 1024L;

            /// <summary>Stored mobile rule: 10 digits starting with 6, 7, 8, or 9.</summary>
            public const string PhonePattern = @"^[6-9][0-9]{9}$";

            /// <summary>Date text the importer parses.</summary>
            public const string DateFormat = "yyyy-MM-dd";

            /// <summary>Header row on every policy sheet.</summary>
            public const int HeaderRowNumber = 1;

            /// <summary>First data row on every policy sheet.</summary>
            public const int FirstDataRowNumber = 2;

            /// <summary>Sample rows written under the header.</summary>
            public const int SampleRowCount = 3;

            /// <summary>Data rows that receive insurer, country, and state dropdowns, starting at row 2.</summary>
            public const int DropdownRowCount = 500;

            /// <summary>Separator between a master code and its name in a dropdown cell.</summary>
            public const string CodeNameSeparator = " - ";

            /// <summary>Workbook name for the company dropdown.</summary>
            public const string CompanyListName = "ImportCompanies";

            /// <summary>Workbook name for the country dropdown.</summary>
            public const string CountryListName = "ImportCountries";

            /// <summary>Prefix for one country's state dropdown. The country code is appended.</summary>
            public const string StateListPrefix = "ImportState_";

            /// <summary>Shortest policy term the sheet accepts.</summary>
            public const int MinPolicyTermYears = 1;

            /// <summary>Longest policy term the sheet accepts.</summary>
            public const int MaxPolicyTermYears = 100;

            /// <summary>Smallest gross premium the sheet accepts.</summary>
            public const decimal MinGrossPremium = 0.01m;

            /// <summary>Upper bound for decimal columns stored as decimal(5,2).</summary>
            public const decimal MaxShortDecimal = 999.99m;

            /// <summary>Yellow fill for a mandatory header.</summary>
            public const string MandatoryHeaderFill = "#FFF2CC";

            /// <summary>Grey fill for an optional header.</summary>
            public const string OptionalHeaderFill = "#F2F2F2";

            /// <summary>Excel text format so dates and mobiles stay strings.</summary>
            public const string TextNumberFormat = "@";

            /// <summary>Two-decimal number format for premiums and sums insured.</summary>
            public const string DecimalNumberFormat = "0.00";

            /// <summary>Whole-number format for term, age, and unoccupancy days.</summary>
            public const string IntegerNumberFormat = "0";

            /// <summary>Note shown on every Y/N header.</summary>
            public const string YesNoNote = "Enter Y or N";

            /// <summary>The only text that stores a Y/N column as true.</summary>
            public const string YesValue = "Y";

            /// <summary>Stored gender values.</summary>
            public const string GenderMale = "M";

            /// <summary>Stored gender values.</summary>
            public const string GenderFemale = "F";

            /// <summary>Stored gender values.</summary>
            public const string GenderOther = "O";

            /// <summary>Fuel text stored as typed because the vehicle list has no electric code.</summary>
            public const string FuelElectric = "Electric";

            /// <summary>Fuel text stored as typed because the vehicle list has no hybrid code.</summary>
            public const string FuelHybrid = "Hybrid";

            /// <summary>Sheet label that maps to the petrol/CNG fuel code.</summary>
            public const string FuelCngAlias = "CNG";

            /// <summary>Sheet label that maps to the own-damage plan code.</summary>
            public const string PlanOwnDamageAlias = "OD";

            /// <summary>First sheet. The importer skips it.</summary>
            public const string InstructionsSheetName = "Instructions";

            /// <summary>Master values for the dropdowns. The importer skips it.</summary>
            public const string ListsSheetName = "Lists";

            /// <summary>Title in the first row of the instructions sheet.</summary>
            public const string InstructionsTitle = "How to use this workbook";

            /// <summary>Motor sheet name.</summary>
            public const string MotorVehicleSheetName = "Motor Vehicle";

            /// <summary>Health sheet name.</summary>
            public const string HealthSheetName = "Health";

            /// <summary>Life sheet name.</summary>
            public const string LifeSheetName = "Life";

            /// <summary>Personal accident sheet name.</summary>
            public const string PersonalAccidentSheetName = "Personal Accident";

            /// <summary>Fire sheet name.</summary>
            public const string FireSheetName = "Fire";

            /// <summary>Burglary sheet name.</summary>
            public const string BurglarySheetName = "Burglary";

            /// <summary>Standard sheet name.</summary>
            public const string StandardSheetName = "Standard";

            /// <summary>Shown when the upload did not finish.</summary>
            public const string RequestFailed = "The import could not be completed.";

            /// <summary>Plain-text rules on the instructions sheet.</summary>
            public static readonly string[] InstructionLines =
            [
                "Each sheet except Instructions and Lists is one policy template. Enter one customer per row. Row 1 is the header. Do not rename the sheets or the headers.",
                "Columns marked with * are always required. Mandatory headers are yellow. Optional headers are grey.",
                "Leave every policy column blank to import the customer only. When any policy column is filled, Policy Number, Insurer Name, Policy Start Date, Policy Term (Years), and Gross Premium are required.",
                "A customer is matched on Mobile and First Name. When that customer already exists, the other customer fields are not changed. A matched customer with no policy on the row is skipped.",
                "When the row includes a policy, an existing customer is reused and the policy is added. Policy Number must be unique in this agency. When that policy number already exists, the row is skipped and nothing is written.",
                "Insurer Name, Country Code, and State Code are dropdowns from this agency's Company, Country, and State masters. Pick a value from the list. Letter case does not matter. The Lists sheet shows the same rows and is not imported.",
                "Choose the country first. The state list then shows that country's states. Leave both blank when the row has no location.",
                "Enter dates as text in yyyy-MM-dd format.",
                "Mobile must be 10 digits and must start with 6, 7, 8, or 9. The column is text so Excel does not drop a digit.",
                "Gender is M, F, or O. For a Y/N column, Y means yes. Any other value, including a blank cell, is stored as no.",
                "Policy Term (Years) is a whole number from 1 to 100. The due date is that anniversary minus one day.",
                "Gross Premium must be at least 0.01 when the row includes a policy.",
                "Delete the three sample rows on each policy sheet before you upload. The third sample row is a customer with no policy."
            ];

            /// <summary>Keeps digits only so a stored phone can be compared with an imported mobile.</summary>
            public static string DigitsOnly(string? value)
            {
                if (string.IsNullOrEmpty(value))
                    return string.Empty;

                var digits = new char[value.Length];
                var count = 0;
                foreach (var character in value)
                {
                    if (character is >= '0' and <= '9')
                        digits[count++] = character;
                }

                return new string(digits, 0, count);
            }

            /// <summary>Column headers. Mandatory headers include the asterisk the sheet shows.</summary>
            public static class Columns
            {
                public const string FirstName = "First Name *";
                public const string LastName = "Last Name";
                public const string Mobile = "Mobile *";
                public const string Email = "Email";
                public const string DateOfBirth = "Date of Birth";
                public const string AnniversaryDate = "Anniversary Date";
                public const string Gender = "Gender";
                public const string AddressLine1 = "Address Line 1";
                public const string AddressLine2 = "Address Line 2";
                public const string City = "City";
                public const string StateCode = "State Code";
                public const string CountryCode = "Country Code";
                public const string ZipCode = "Zip Code";
                public const string PolicyNumber = "Policy Number";
                public const string InsurerName = "Insurer Name";
                public const string PolicyStartDate = "Policy Start Date";
                public const string PolicyTermYears = "Policy Term (Years)";
                public const string GrossPremium = "Gross Premium";
                public const string NetPremium = "Net Premium";
                public const string OdPremium = "OD Premium";
                public const string NoClaimBonus = "No Claim Bonus";
                public const string Dealer = "Dealer";
                public const string Sm = "SM";
                public const string PaymentMode = "Payment Mode";
                public const string TransactionReference = "Transaction Reference";
                public const string BankName = "Bank Name";
                public const string VehicleNo = "Vehicle No";
                public const string Make = "Make";
                public const string Model = "Model";
                public const string ChassisNo = "Chassis No";
                public const string Segment = "Segment";
                public const string Fuel = "Fuel";
                public const string PlanType = "Plan Type";
                public const string VehicleIdv = "Vehicle IDV";
                public const string PremisesAddress = "Premises Address";
                public const string PremisesCity = "Premises City";
                public const string PremisesPinCode = "Premises Pin Code";
                public const string OccupancyType = "Occupancy Type";
                public const string ConstructionClass = "Construction Class";
                public const string BuildingAgeYears = "Building Age (Years)";
                public const string FloorNumber = "Floor Number";
                public const string HypothecationBank = "Hypothecation Bank";
                public const string PreviousLoss = "Previous Loss (Y/N)";
                public const string DeductibleAmount = "Deductible Amount";
                public const string BasisOfValuation = "Basis of Valuation";
                public const string BuildingSumInsured = "Building Sum Insured";
                public const string PlantMachinerySumInsured = "Plant & Machinery Sum Insured";
                public const string StockSumInsured = "Stock Sum Insured";
                public const string FurnitureFixturesSumInsured = "Furniture & Fixtures Sum Insured";
                public const string HazardousGoods = "Hazardous Goods (Y/N)";
                public const string FireProtectionMeasures = "Fire Protection Measures";
                public const string FireNoc = "Fire NOC (Y/N)";
                public const string DistanceToFireStationKm = "Distance to Fire Station (Km)";
                public const string FloaterPolicy = "Floater Policy (Y/N)";
                public const string IncludeStfi = "Include STFI (Y/N)";
                public const string IncludeEarthquake = "Include Earthquake (Y/N)";
                public const string IncludeTerrorism = "Include Terrorism (Y/N)";
                public const string CoverageBasis = "Coverage Basis";
                public const string FirstLossPercentage = "First Loss Percentage";
                public const string StockInTradeSumInsured = "Stock in Trade Sum Insured";
                public const string CashInSafeSumInsured = "Cash in Safe Sum Insured";
                public const string CashInTransitSumInsured = "Cash in Transit Sum Insured";
                public const string PhysicalSecurityMeasures = "Physical Security Measures";
                public const string ElectronicSecuritySystems = "Electronic Security Systems";
                public const string Guard24x7 = "24x7 Guard (Y/N)";
                public const string SafeMakeAndModel = "Safe Make & Model";
                public const string MaxUnoccupancyDays = "Max Unoccupancy Days";
                public const string IncludeTheftExtension = "Include Theft Extension (Y/N)";
                public const string IncludeRsmd = "Include RSMD (Y/N)";
            }

            /// <summary>Column sizes taken from the tenant tables so a row fails before SQL rejects it.</summary>
            public static class Limits
            {
                public const int Name = 50;
                public const int Email = 100;
                public const int Address = 250;
                public const int City = 100;
                public const int ZipCode = 10;
                public const int PolicyNumber = 100;
                public const int Dealer = 50;
                public const int Sm = 50;
                public const int PaymentMode = 50;
                public const int TransactionReference = 100;
                public const int BankName = 50;
                public const int VehicleNo = 50;
                public const int VehicleName = 100;
                public const int Segment = 50;
                public const int Fuel = 50;
                public const int PlanType = 50;
                public const int PremisesAddress = 500;
                public const int PremisesCity = 100;
                public const int PremisesPinCode = 10;
                public const int FloorNumber = 20;
                public const int HypothecationBank = 150;
                public const int FireProtectionMeasures = 250;
                public const int PhysicalSecurityMeasures = 250;
                public const int ElectronicSecuritySystems = 250;
                public const int SafeMakeAndModel = 100;
            }

            /// <summary>Messages returned to the person uploading the workbook.</summary>
            public static class Messages
            {
                public const string FileMissing = "Choose an .xls or .xlsx file.";
                public const string FileType = "Only .xls and .xlsx files can be imported.";
                public const string FileTooLarge = "The file is larger than 5 MB.";
                public const string CallerMissing = "The signed-in agency or user could not be read. Sign in again.";
                public const string WorkbookUnreadable = "The file could not be read as an Excel workbook.";
                public const string RowSaveFailed = "The row could not be saved.";
                public const string FirstNameRequired = "First Name is required.";
                public const string MobileRequired = "Mobile is required.";
                public const string MobileInvalid = "Mobile must be 10 digits and start with 6, 7, 8, or 9.";
                public const string EmailInvalid = "Email is not a valid address.";
                public const string GenderInvalid = "Gender must be M, F, or O.";
                public const string PolicyNumberRequired = "Policy Number is required.";
                public const string InsurerRequired = "Insurer Name is required.";
                public const string InsurerNotFoundFormat = "Insurer '{0}' not found in company master.";
                public const string StartDateRequired = "Policy Start Date is required.";
                public const string StartDateInvalid = "Policy Start Date cannot be parsed as a date.";
                public const string TermInvalid = "Policy Term (Years) must be a whole number from 1 to 100.";
                public const string GrossPremiumInvalid = "Gross Premium must be a decimal of at least 0.01.";
                public const string NoActiveInsuranceTypeFormat = "No active insurance type for {0}. Configure it in Insurance Type master first.";
                public const string RowErrorFormat = "Sheet {0}, Row {1}: {2}";
                public const string TooLongFormat = "{0} must be at most {1} characters.";
                public const string DateInvalidFormat = "{0} must be a date in yyyy-MM-dd format.";
                public const string NonNegativeDecimalFormat = "{0} must be a decimal of at least 0.";
                public const string BoundedDecimalFormat = "{0} must be a decimal from 0 to 999.99.";
                public const string WholeNumberFormat = "{0} must be a whole number of at least 0.";
                public const string CodedValueFormat = "{0} '{1}' is not a recognised value.";
                public const string CountryNotFoundFormat = "Country Code '{0}' was not found in country master.";
                public const string StateNotFoundFormat = "State Code '{0}' was not found for the country.";
                public const string StateNeedsCountry = "State Code requires a Country Code.";
                public const string MissingColumnFormat = "Missing column '{0}'.";
                public const string OutdatedTemplate = "This sheet uses an older template. Download a new template and upload that file.";
                public const string DropdownErrorTitle = "Select a value";
                public const string InsurerDropdown = "Select an insurer from the list.";
                public const string CountryDropdown = "Select a country from the list.";
                public const string StateDropdown = "Select a state for the chosen country.";
            }

            /// <summary>Headers on the Lists sheet.</summary>
            public static class ListHeaders
            {
                public const string CompanyName = "Company Name";
                public const string CountryCode = "Country Code";
                public const string CountryName = "Country Name";
                public const string StateCode = "State Code";
                public const string StateName = "State Name";
                public const string StateCountryCode = "State Country Code";
                public const string CountryLabel = "Country";
            }

            /// <summary>Column numbers on the Lists sheet.</summary>
            public static class ListColumns
            {
                public const int CompanyName = 1;
                public const int CountryCode = 2;
                public const int CountryName = 3;
                public const int StateCode = 4;
                public const int StateName = 5;
                public const int StateCountryCode = 6;
                public const int CountryLabel = 7;
                public const int StateListsStart = 8;
            }
        }

        /// <summary>
        /// Shared object-storage limits and default upload extensions.
        /// </summary>
        public static class ObjectStorage
        {
            /// <summary>Configuration section name.</summary>
            public const string SectionName = "ObjectStorage";

            /// <summary>Default pre-signed URL lifetime in minutes.</summary>
            public const int DefaultPresignedUrlMinutes = 5;

            /// <summary>Shortest allowed pre-signed URL lifetime in minutes.</summary>
            public const int MinPresignedUrlMinutes = 1;

            /// <summary>Longest allowed pre-signed URL lifetime in minutes.</summary>
            public const int MaxPresignedUrlMinutes = 15;

            /// <summary>Default maximum upload size in bytes (1 MB).</summary>
            public const long DefaultMaxUploadBytes = 1048576;

            /// <summary>R2 S3-compatible host suffix.</summary>
            public const string EndpointHostSuffix = "r2.cloudflarestorage.com";

            /// <summary>S3 authentication region required by Cloudflare R2.</summary>
            public const string AuthenticationRegion = "auto";

            /// <summary>Generic storage failure text. Never includes a credential or a signed URL.</summary>
            public const string OperationFailedMessage = "Object storage operation failed.";

            /// <summary>Prefix reserved for Development diagnostics objects.</summary>
            public const string DiagnosticsKeyPrefix = "diagnostics/";

            /// <summary>Default allowed upload extensions, without a leading dot.</summary>
            public static readonly string[] DefaultAllowedExtensions = []; //["pdf", "jpg", "jpeg", "png"];
        }

        /// <summary>
        /// Messages, defaults, and limits for customer and policy documents.
        /// </summary>
        public static class Documents
        {
            /// <summary>Configuration section name.</summary>
            public const string SectionName = "Documents";

            /// <summary>Default maximum files in one upload request.</summary>
            public const int DefaultMaxFilesPerRequest = 5;

            /// <summary>Default maximum customer-level documents.</summary>
            public const int DefaultMaxFilesPerCustomer = 10;

            /// <summary>Default maximum documents on one policy.</summary>
            public const int DefaultMaxFilesPerPolicy = 25;

            /// <summary>Default maximum display-name length.</summary>
            public const int DefaultMaxDisplayNameLength = 150;

            /// <summary>Extra bytes added to the request body limit above files times max size.</summary>
            public const long RequestBodyOverheadBytes = 1048576;

            /// <summary>Hint shown until the customer or policy is saved.</summary>
            public const string SaveBeforeAttach = "Save the customer to attach documents.";

            /// <summary>Hint shown on an unsaved policy card.</summary>
            public const string SavePolicyBeforeAttach = "Save the policy to attach documents.";

            /// <summary>Hint shown while a new customer can select documents that upload after save.</summary>
            public const string UploadAfterCustomerSave = "Selected documents are uploaded after the customer is saved.";

            /// <summary>Hint shown while a new policy can select documents that upload after save.</summary>
            public const string UploadAfterPolicySave = "Selected documents are uploaded after the policy is saved.";

            /// <summary>Shown when the documents list is empty.</summary>
            public const string EmptyList = "No documents attached.";

            /// <summary>Shown when a document type is missing or not in the configured list.</summary>
            public const string InvalidDocumentType = "Select a document type from the list.";

            /// <summary>Shown when the display name is longer than the configured maximum.</summary>
            public const string DisplayNameTooLong = "The display name is too long.";

            /// <summary>Shown when the request has more files than MaxFilesPerRequest.</summary>
            public const string TooManyFilesInRequest = "Too many files in this upload.";

            /// <summary>Shown when the customer-level file-count limit is reached.</summary>
            public const string CustomerFileLimitReached = "This customer already has the maximum number of documents.";

            /// <summary>Shown when the policy file-count limit is reached.</summary>
            public const string PolicyFileLimitReached = "This policy already has the maximum number of documents.";

            /// <summary>Shown when a customer or policy token cannot be read.</summary>
            public const string InvalidReference = "Invalid document reference.";

            /// <summary>Shown when the customer or policy cannot be opened.</summary>
            public const string NotFound = "The document could not be found.";

            /// <summary>Shown when object storage fails. Never includes a provider detail.</summary>
            public const string StorageUnavailable = "Documents are temporarily unavailable. Please try again later.";

            /// <summary>Shown after a successful upload of one file.</summary>
            public const string UploadSucceeded = "Document uploaded.";

            /// <summary>Shown after a successful delete.</summary>
            public const string DeleteSucceeded = "Document removed.";

            /// <summary>Shown when a delete cannot be completed.</summary>
            public const string DeleteFailed = "The document could not be removed.";

            /// <summary>Default customer document types.</summary>
            public static readonly (string Code, string Label)[] DefaultCustomerDocumentTypes =
            [
                //("Photo", "Photo"),
                //("IdProof", "ID proof"),
                //("AddressProof", "Address proof"),
                //("PanCard", "PAN card"),
                //("Other", "Other")
            ];

            /// <summary>Default policy document types.</summary>
            public static readonly (string Code, string Label)[] DefaultPolicyDocumentTypes =
            [
                //("PolicyCopy", "Policy copy"),
                //("ProposalForm", "Proposal form"),
                //("PreviousPolicy", "Previous policy"),
                //("Invoice", "Invoice"),
                //("ClaimDocument", "Claim document"),
                //("Other", "Other")
            ];
        }

        /// <summary>
        /// Limits and messages for agency-defined role create and edit.
        /// </summary>
        public static class AgencyRoles
        {
            /// <summary>Maximum stored length of RoleName.</summary>
            public const int RoleNameMaxLength = 100;

            /// <summary>Maximum stored length of Description.</summary>
            public const int DescriptionMaxLength = 500;

            /// <summary>SQL Server rowversion token length in bytes.</summary>
            public const int RowVersionLength = 8;

            /// <summary>Shown when Role Name is empty or whitespace.</summary>
            public const string RoleNameRequired = "Role name is required.";

            /// <summary>Shown when Role Name exceeds 100 characters.</summary>
            public const string RoleNameTooLong = "Role name cannot exceed 100 characters.";

            /// <summary>Shown when another non-deleted role in this tenant already uses the name.</summary>
            public const string RoleNameDuplicate = "A role with this name already exists.";

            /// <summary>Shown when Description exceeds 500 characters.</summary>
            public const string DescriptionTooLong = "Description cannot exceed 500 characters.";

            /// <summary>Shown after a role is created.</summary>
            public const string Created = "Role created successfully.";

            /// <summary>Shown after a role is updated.</summary>
            public const string Updated = "Role updated successfully.";

            /// <summary>Shown when an edit uses a stale RowVersion.</summary>
            public const string ConcurrencyConflict = "This role has been modified by another user. Please reload the page and try again.";

            /// <summary>Shown when the concurrency token is missing or not a valid rowversion.</summary>
            public const string InvalidConcurrencyToken = "The role could not be updated. Please reload the page and try again.";

            /// <summary>Shown when the signed-in agency or user cannot be read.</summary>
            public const string CallerMissing = "The signed-in agency or user could not be read. Sign in again.";

            /// <summary>Shown after a role is activated from the listing.</summary>
            public const string Activated = "Role activated successfully.";

            /// <summary>Shown after a role is deactivated from the listing.</summary>
            public const string Deactivated = "Role deactivated successfully.";

            /// <summary>Shown after a role is soft-deleted from the listing.</summary>
            public const string Deleted = "Role deleted successfully.";

            /// <summary>Shown when the role id does not match a role in this tenant.</summary>
            public const string NotFound = "Role not found.";

            /// <summary>Shown when activation is requested for a role that is already active.</summary>
            public const string AlreadyActive = "This role is already active.";

            /// <summary>Shown when deactivation is requested for a role that is already inactive.</summary>
            public const string AlreadyInactive = "This role is already inactive.";

            /// <summary>Shown when a lifecycle operation targets a role that is already soft-deleted.</summary>
            public const string AlreadyDeleted = "This role has already been deleted.";

            /// <summary>Shown when a status change cannot be completed.</summary>
            public const string StatusUpdateFailure = "Unable to update the role status.";

            /// <summary>Shown when a soft delete cannot be completed.</summary>
            public const string DeleteFailure = "Unable to delete the role.";

            /// <summary>Shown when a listing status change or delete uses a stale RowVersion.</summary>
            public const string LifecycleConcurrencyConflict = "This role has been modified by another user. Please review the latest details and try again.";

            /// <summary>Shown when a listing lifecycle request is missing a required identifier or concurrency token.</summary>
            public const string InvalidLifecycleToken = "The role could not be updated. Please refresh the listing and try again.";

            /// <summary>Tooltip and listing action label for the permission preview page.</summary>
            public const string ManagePermissions = "Manage Permissions";

            /// <summary>Banner shown on the permission matrix. Employee permission enforcement covers My Leads and the five tenant masters.</summary>
            public const string PermissionSaveNotice = "Permissions saved here will be assigned to this role. Employee permissions are enforced in My Leads, Company, Country, State, Insurance Type and Lead Status.";

            /// <summary>Shown on the permission matrix when the selected role is inactive.</summary>
            public const string PermissionPreviewInactiveRole = "This role is currently inactive. Opening this page does not activate it.";

            /// <summary>Shown after a successful permission save.</summary>
            public const string PermissionsSaved = "Role permissions saved successfully.";

            /// <summary>Shown when the submitted selection matches the stored grants.</summary>
            public const string PermissionsUnchanged = "No permission changes were detected.";

            /// <summary>Shown when a permission save uses a stale role RowVersion.</summary>
            public const string PermissionConcurrencyConflict = "Permissions for this role have been updated by another user. Please reload the latest permissions before saving.";

            /// <summary>Shown when the submitted catalogue version does not match the running catalogue.</summary>
            public const string PermissionCatalogChanged = "The permission catalogue has changed. Please reload the latest permissions before saving.";

            /// <summary>Shown when a permission save request is missing required values.</summary>
            public const string PermissionSaveInvalidRequest = "The permission selection could not be saved. Please reload the page and try again.";

            /// <summary>Shown when one or more submitted permission codes are not valid catalogue grants.</summary>
            public const string PermissionSaveInvalidSelection = "One or more selected permissions are not valid. Please reload the page and try again.";

            /// <summary>Shown when all grants would be removed without the required confirmation.</summary>
            public const string PermissionRemoveAllRequired = "Confirm that you want to remove all permissions from this role.";

            /// <summary>Shown when a permission save cannot be completed.</summary>
            public const string PermissionSaveFailure = "Unable to save role permissions.";

            /// <summary>Shown when a submitted selection is missing one or more prerequisites. {0} lists the missing pairs.</summary>
            public const string PermissionSaveMissingDependencies = "The permission selection is missing required permissions. {0}";

            /// <summary>One missing prerequisite in a save rejection. {0} dependent name; {1} module name; {2} missing prerequisite name.</summary>
            public const string PermissionSaveMissingDependencyItem = "{0} in {1} requires {2}.";

            /// <summary>Warning shown when saved grants are missing prerequisites.</summary>
            public const string PermissionDependencyWarning = "Some saved permissions require additional permissions. Review the highlighted items before saving.";

            /// <summary>Button that adds missing prerequisites to the temporary selection.</summary>
            public const string ResolveMissingDependencies = "Resolve Missing Dependencies";

            /// <summary>Tooltip and listing action label for Clone Role.</summary>
            public const string CloneRole = "Clone Role";

            /// <summary>Shown after a role is cloned successfully.</summary>
            public const string Cloned = "Role cloned successfully.";

            /// <summary>Banner shown on the Clone Role page.</summary>
            public const string CloneRoleNotice = "You are creating a new role using the selected role's permissions. Changes made here will not affect the original role.";

            /// <summary>Shown when Clone Role is opened for an inactive source role.</summary>
            public const string CloneInactiveSourceRole = "The source role is currently inactive. The new role will be created as Active. Cloning does not activate the original role.";

            /// <summary>Shown when the source role stores permission codes that are no longer in the catalogue.</summary>
            public const string CloneObsoletePermissions = "Some historical permissions on the source role are no longer available and will not be copied to the new role.";

            /// <summary>Shown when a clone uses a stale source role RowVersion.</summary>
            public const string CloneConcurrencyConflict = "The source role has been modified. Please reload its latest configuration before creating the new role.";

            /// <summary>Shown when a clone request is missing required values.</summary>
            public const string CloneInvalidRequest = "The new role could not be created. Please reload the page and try again.";

            /// <summary>Shown when a clone cannot be completed.</summary>
            public const string CloneFailure = "Unable to clone the role.";

            /// <summary>Shown when the new role name matches the source role name.</summary>
            public const string CloneRoleNameMustDiffer = "The new role name must be different from the source role name.";

            /// <summary>Shown when an empty permission selection is submitted without confirmation.</summary>
            public const string CloneEmptySelectionRequired = "Confirm that you want to create the new role without any granted permissions.";

            /// <summary>Shown when a role cannot be deleted because employees are still assigned. {0} is the assigned count.</summary>
            public const string DeleteBlockedByAssignments = "This role is assigned to {0} employee(s). Reassign or remove those assignments before deleting the role.";

            /// <summary>Deactivation confirmation when employees keep the inactive role. {0} is the role name; {1} is the assigned count.</summary>
            public const string DeactivateAssignedRole = "Are you sure you want to deactivate the role \"{0}\"? {1} employee assignment(s) will be kept. The inactive role cannot be newly assigned.";
        }

        /// <summary>
        /// Labels, audit action names, and messages for employee agency-role assignment.
        /// </summary>
        public static class AgencyUserRoles
        {
            /// <summary>Audit action for the first assignment of a role to an employee.</summary>
            public const string ActionRoleAssigned = "RoleAssigned";

            /// <summary>Audit action for replacing an employee's assigned role.</summary>
            public const string ActionRoleReassigned = "RoleReassigned";

            /// <summary>Audit action for removing an employee's assigned role.</summary>
            public const string ActionRoleUnassigned = "RoleUnassigned";

            /// <summary>Listing and form label when an employee has no mapping.</summary>
            public const string UnassignedLabel = "Unassigned";

            /// <summary>Audit snapshot used when no role is assigned.</summary>
            public const string UnassignedSnapshot = "Unassigned";

            /// <summary>Listing label when the tenant assignment lookup failed.</summary>
            public const string UnavailableLabel = "Unavailable";

            /// <summary>Fallback role name stored in audit when the role row cannot be read.</summary>
            public const string UnknownRoleSnapshot = "Unknown";

            /// <summary>Removal reason recorded when a deleted employee mapping is cleaned up.</summary>
            public const string EmployeeDeletedReason = "EmployeeDeleted";

            /// <summary>Removal reason recorded when a mapping no longer matches a live agency employee.</summary>
            public const string StaleMappingReason = "StaleMapping";

            /// <summary>Help text under the Assigned Role dropdown.</summary>
            public const string AssignmentHelpText = "The agency role is optional. You can assign it later from Edit user. Employee permissions are enforced in My Leads, Company, Country, State, Insurance Type and Lead Status.";

            /// <summary>Shown when the tenant has no active roles to assign.</summary>
            public const string NoActiveRoles = "No active agency roles are available. Create a role under Access Management > Roles, or leave this employee unassigned.";

            /// <summary>Warning when the employee keeps an inactive assigned role.</summary>
            public const string InactiveAssignedRoleWarning = "The assigned role is inactive. You can keep it, replace it with an active role, or remove it.";

            /// <summary>Shown after employee details were saved but the role assignment failed.</summary>
            public const string PartialAssignmentFailure = "The employee was saved, but the agency role assignment was not updated. Open Edit user to retry the role assignment.";

            /// <summary>Shown after employee creation succeeded and role assignment failed.</summary>
            public const string PartialCreateAssignmentFailure = "The employee was created, but the agency role was not assigned. Open Edit user to assign the role. Saving this form again will not create a second employee with the same username.";

            /// <summary>Shown when another administrator changed the assignment.</summary>
            public const string AssignmentConcurrencyConflict = "This employee's role assignment has been changed by another user. Reload the page and try again.";

            /// <summary>Shown when the selected role cannot be assigned.</summary>
            public const string InvalidAssignedRole = "Select an active agency role, or leave the employee unassigned.";

            /// <summary>Shown when the employee cannot receive a role assignment.</summary>
            public const string InvalidAssignmentTarget = "This employee cannot receive an agency role assignment.";

            /// <summary>Shown after Master delete succeeded and tenant assignment cleanup failed.</summary>
            public const string DeleteCleanupFailure = "The employee was deleted, but the agency role assignment could not be removed. Retry assignment cleanup.";

            /// <summary>Warning when reactivating an employee whose assigned role is inactive.</summary>
            public const string ReactivateInactiveRoleWarning = "This employee was reactivated. The assigned agency role is inactive and was left unchanged.";
        }

        /// <summary>
        /// Labels and messages for the employee effective permission preview.
        /// </summary>
        public static class EmployeePermissions
        {
            /// <summary>Listing action label and tooltip.</summary>
            public const string ViewPermissions = "View Permissions";

            /// <summary>Preview page title.</summary>
            public const string PageTitle = "Employee Permissions";

            /// <summary>Informational banner. Employee permission enforcement covers My Leads and the five tenant masters.</summary>
            public const string PreviewNotice = "This preview shows permissions calculated from the employee's current role configuration and any stored individual overrides. Employee permissions are enforced in My Leads, Company, Country, State, Insurance Type and Lead Status.";

            /// <summary>Permission source label when grants come from the assigned role.</summary>
            public const string InheritedFromRole = "Inherited from Role";

            /// <summary>Permission source label when no role is assigned.</summary>
            public const string NoPermissionSource = "None";

            /// <summary>Shown when the employee has no assigned role.</summary>
            public const string UnassignedWarning = "This employee has no assigned role. Assign an active role to configure employee permissions.";

            /// <summary>Shown when the assigned role is inactive.</summary>
            public const string InactiveRoleWarning = "The assigned role is inactive. Its configured permissions are preserved, but no permissions are currently effective under this configuration.";

            /// <summary>Shown when the employee account is inactive.</summary>
            public const string InactiveEmployeeWarning = "The employee account is inactive. Configured role permissions remain visible for review, but no permissions are currently effective.";

            /// <summary>Shown when the assignment points to a missing or deleted role.</summary>
            public const string UnavailableRoleWarning = "The assigned role is missing or deleted. No permissions are currently effective. The assignment was not changed.";

            /// <summary>Shown when stored grants miss one or more current prerequisites.</summary>
            public const string MissingDependencyWarning = "Some configured permissions are missing required permissions. Those items stay unavailable until the role grants include the missing prerequisites.";

            /// <summary>Shown when stored grants include codes that are no longer in the catalogue.</summary>
            public const string ObsoletePermissionWarning = "Some historical permissions on the assigned role are no longer available and are excluded from this preview.";

            /// <summary>Shown when permission information cannot be retrieved.</summary>
            public const string RetrievalFailure = "Employee permissions could not be loaded. The preview does not assume that access is granted or unassigned.";

            /// <summary>Tooltip when a permission is granted through the assigned role. {0} is the role name.</summary>
            public const string GrantedThroughRole = "Granted through {0}.";

            /// <summary>Tooltip when a permission is not granted by the assigned role. {0} is the role name.</summary>
            public const string NotGrantedByRole = "Not granted by {0}.";

            /// <summary>Tooltip when a configured permission is unavailable because the role is inactive. {0} is the role name.</summary>
            public const string ConfiguredRoleInactive = "Configured in {0}, but the role is inactive.";

            /// <summary>Tooltip when a permission is unavailable because the employee is inactive.</summary>
            public const string EmployeeInactiveReason = "The employee account is inactive.";

            /// <summary>Tooltip when a permission is unavailable because no role is assigned.</summary>
            public const string UnassignedReason = "No agency role is assigned.";

            /// <summary>Tooltip when a permission is unavailable because the assigned role is missing or deleted.</summary>
            public const string RoleUnavailableReason = "The assigned role is missing or deleted.";

            /// <summary>Tooltip when a configured permission is missing prerequisites. {0} lists display names.</summary>
            public const string MissingPrerequisiteReason = "Unavailable because {0} is not granted.";

            /// <summary>Tooltip when a configured permission is missing several prerequisites. {0} lists display names.</summary>
            public const string MissingPrerequisitesReason = "Unavailable because {0} are not granted.";

            /// <summary>Shortcut label to the assigned role permission page.</summary>
            public const string ManageRolePermissions = "Manage Role Permissions";

            /// <summary>Explains that role permission changes affect every assigned employee.</summary>
            public const string ManageRolePermissionsHelp = "Changes to this role affect all employees assigned to it.";

            /// <summary>Shortcut label for an unassigned employee.</summary>
            public const string AssignRole = "Assign Role";
        }

        /// <summary>
        /// Labels and messages for employee-level permission overrides.
        /// </summary>
        public static class EmployeePermissionOverrides
        {
            /// <summary>Listing action label and tooltip.</summary>
            public const string CustomizePermissions = "Customize Permissions";

            /// <summary>Customization page title.</summary>
            public const string PageTitle = "Customize Employee Permissions";

            /// <summary>Informational banner. Employee permission enforcement covers My Leads and the five tenant masters.</summary>
            public const string CustomizeNotice = "Changes on this page apply to this employee only. The assigned role and colleagues who share that role stay unchanged. Employee permissions are enforced in My Leads, Company, Country, State, Insurance Type and Lead Status.";

            /// <summary>Shown when the employee cannot be customized because no role is assigned.</summary>
            public const string UnassignedReadOnly = "This employee has no assigned role. Assign an active role before customizing permissions.";

            /// <summary>Shown when the employee or role is inactive and editing is suppressed.</summary>
            public const string InactiveReadOnly = "Permission editing is unavailable while the employee or assigned role is inactive. A confirmed reset can still remove stored overrides.";

            /// <summary>Shown after a successful override save.</summary>
            public const string Saved = "Employee permission overrides saved successfully.";

            /// <summary>Shown after a successful complete reset.</summary>
            public const string Reset = "Employee permission overrides were reset. The employee now inherits the assigned role.";

            /// <summary>Shown when the submitted overrides match the stored collection.</summary>
            public const string Unchanged = "No permission override changes were detected.";

            /// <summary>Shown when a save uses a stale assignment, role, override, or catalogue token.</summary>
            public const string ConcurrencyConflict = "This employee's permission configuration has been changed by another user. Reload the page and try again.";

            /// <summary>Shown when the submitted catalogue version does not match the running catalogue.</summary>
            public const string CatalogChanged = "The permission catalogue has changed. Please reload the latest permissions before saving.";

            /// <summary>Shown when the save request is missing required values or a complete snapshot.</summary>
            public const string InvalidRequest = "The permission overrides could not be saved. Please reload the page and try again.";

            /// <summary>Shown when one or more submitted codes or states are not valid.</summary>
            public const string InvalidSelection = "One or more permission overrides are not valid. Please reload the page and try again.";

            /// <summary>Shown when an explicit Allow is missing prerequisites. {0} lists the missing pairs.</summary>
            public const string MissingDependencies = "The permission overrides are missing required permissions. {0}";

            /// <summary>One missing prerequisite in a save rejection. {0} dependent name; {1} missing prerequisite name.</summary>
            public const string MissingDependencyItem = "{0} requires {1}.";

            /// <summary>Shown when every stored override would be removed without confirmation.</summary>
            public const string ResetAllRequired = "Confirm that you want to remove all permission overrides for this employee.";

            /// <summary>Shown when a save or reset cannot be completed.</summary>
            public const string SaveFailure = "Unable to save employee permission overrides.";

            /// <summary>Shown when the employee cannot receive override changes.</summary>
            public const string InvalidTarget = "This employee cannot receive permission override changes.";

            /// <summary>Shown when customization information cannot be retrieved.</summary>
            public const string RetrievalFailure = "Employee permission overrides could not be loaded. The page does not assume that access is granted or unassigned.";

            /// <summary>Permission source when the employee inherits a role grant.</summary>
            public const string InheritedAllow = "Inherited from Role";

            /// <summary>Permission source when the role does not grant the permission and no override exists.</summary>
            public const string InheritedNotGranted = "Not granted by Role";

            /// <summary>Permission source when the employee has an explicit Allow.</summary>
            public const string ExplicitAllow = "Explicit Allow";

            /// <summary>Permission source when the employee has an explicit Deny.</summary>
            public const string ExplicitDeny = "Explicit Deny";

            /// <summary>Shown when stored overrides include codes that are no longer in the catalogue.</summary>
            public const string ObsoleteOverrideWarning = "Some historical permission overrides are no longer available. They are excluded from effective access and stay stored until a confirmed complete reset.";

            /// <summary>Shown when an explicit Allow is missing prerequisites after a role change.</summary>
            public const string MissingAllowPrerequisiteWarning = "Some explicit Allow overrides are missing required permissions. Those items stay unavailable until the missing prerequisites are allowed or inherited.";

            /// <summary>Reassignment warning. {0} is the current override count.</summary>
            public const string ReassignmentOverrideWarning = "This employee has {0} permission override(s). Changing the role clears those overrides unless you deliberately retain selected exceptions.";

            /// <summary>Unassignment warning. {0} is the current override count.</summary>
            public const string UnassignmentOverrideWarning = "Removing the assigned role also removes {0} permission override(s). A later assignment starts with inheritance only.";
        }

        /// <summary>
        /// Limits and developer-facing validation messages for the centralized permission catalogue.
        /// </summary>
        public static class PermissionCatalog
        {
            /// <summary>Maximum length of a permission code.</summary>
            public const int PermissionCodeMaxLength = 120;

            /// <summary>Thrown when a module key is empty.</summary>
            public const string EmptyModuleKey = "Permission catalogue module key cannot be empty.";

            /// <summary>Thrown when a module display name is missing. {0} is the module key.</summary>
            public const string MissingModuleDisplayName = "Permission catalogue module '{0}' is missing a display name.";

            /// <summary>Thrown when two modules share a key, ignoring case. {0} is the module key.</summary>
            public const string DuplicateModuleKey = "Permission catalogue contains a duplicate module key '{0}'.";

            /// <summary>Thrown when a permission code is empty.</summary>
            public const string EmptyPermissionCode = "Permission catalogue contains an empty permission code.";

            /// <summary>Thrown when a permission code exceeds the maximum length. {0} is the code; {1} is the limit.</summary>
            public const string PermissionCodeTooLong = "Permission code '{0}' exceeds the maximum length of {1} characters.";

            /// <summary>Thrown when a permission display name is missing. {0} is the permission code.</summary>
            public const string MissingPermissionDisplayName = "Permission '{0}' is missing a display name.";

            /// <summary>Thrown when a permission references an unknown module. {0} is the code; {1} is the module key.</summary>
            public const string InvalidModuleReference = "Permission '{0}' references unknown module '{1}'.";

            /// <summary>Thrown when two permission codes match, including case-only duplicates. {0} is the code.</summary>
            public const string DuplicatePermissionCode = "Permission catalogue contains a duplicate permission code '{0}'.";

            /// <summary>Thrown when two standard permissions occupy the same module and action. {0} is the module; {1} is the action.</summary>
            public const string DuplicateStandardMatrixCell = "Permission catalogue module '{0}' has more than one standard permission for action '{1}'.";

            /// <summary>Thrown when a standard permission uses the Advanced action. {0} is the code.</summary>
            public const string StandardPermissionUsesAdvancedAction = "Standard permission '{0}' cannot use the Advanced action.";

            /// <summary>Thrown when an advanced permission uses a standard action. {0} is the code.</summary>
            public const string AdvancedPermissionUsesStandardAction = "Advanced permission '{0}' must use the Advanced action.";

            /// <summary>Thrown when a required permission identifier is empty. {0} is the dependent code.</summary>
            public const string EmptyRequiredPermission = "Permission '{0}' lists an empty prerequisite.";

            /// <summary>Thrown when a permission requires itself. {0} is the code.</summary>
            public const string SelfReferencingDependency = "Permission '{0}' cannot require itself.";

            /// <summary>Thrown when a permission lists the same prerequisite twice. {0} is the dependent code; {1} is the prerequisite.</summary>
            public const string DuplicateRequiredPermission = "Permission '{0}' lists prerequisite '{1}' more than once.";

            /// <summary>Thrown when a prerequisite is not a registered catalogue permission. {0} is the dependent code; {1} is the prerequisite.</summary>
            public const string UnregisteredRequiredPermission = "Permission '{0}' requires unregistered permission '{1}'.";

            /// <summary>Thrown when a dependency cycle is found. {0} is the cycle path.</summary>
            public const string CircularDependency = "Permission catalogue contains a circular dependency: {0}.";

            /// <summary>Tooltip when a permission has one prerequisite. {0} is the prerequisite display name.</summary>
            public const string RequiresOnePermission = "Requires {0}.";

            /// <summary>Tooltip when a permission has two prerequisites. {0} and {1} are display names.</summary>
            public const string RequiresTwoPermissions = "Requires {0} and {1}.";

            /// <summary>Tooltip when a permission has more than two prerequisites. {0} is the leading names; {1} is the last name.</summary>
            public const string RequiresManyPermissions = "Requires {0}, and {1}.";
        }

        /// <summary>
        /// Labels and messages for the executive dashboard sales charts and lead follow-up grid.
        /// </summary>
        public static class Dashboard
        {
            /// <summary>Label beside the sales-chart period dropdown.</summary>
            public const string PeriodLabel = "Period";

            /// <summary>Shown when a period change cannot load the sales charts.</summary>
            public const string SalesChartsLoadFailed = "Unable to load the sales charts.";

            /// <summary>Shown on a sales chart when the selected period has no premium.</summary>
            public const string NoSalesForPeriod = "No sales for the selected period.";

            /// <summary>Heading of the lead follow-up card.</summary>
            public const string LeadFollowUpsTitle = "Today's Lead Follow-ups";

            /// <summary>Subtext of the lead follow-up card.</summary>
            public const string LeadFollowUpsSubtext = "Leads whose next follow-up is today.";

            /// <summary>Placeholder button label on a lead follow-up row.</summary>
            public const string LeadFollowUpReminderLabel = "Send Reminder";

            /// <summary>Title on the placeholder lead reminder button.</summary>
            public const string LeadFollowUpReminderUnavailable = "Reminder sending for leads is not available yet.";
        }

        /// <summary>
        /// Defaults and provider names for the permission snapshot cache.
        /// Cross-request reuse stays off until configuration explicitly enables Memory mode.
        /// </summary>
        public static class PermissionCache
        {
            /// <summary>Configuration section that holds permission cache settings.</summary>
            public const string SectionName = "PermissionCache";

            /// <summary>In-process memory provider name.</summary>
            public const string MemoryProvider = "Memory";

            /// <summary>No-op provider name. This is the default.</summary>
            public const string DisabledProvider = "Disabled";

            /// <summary>Application namespace written into every cache key.</summary>
            public const string ApplicationNamespace = "InsureSysManagement";

            /// <summary>Cache payload format version. Unknown versions are ignored.</summary>
            public const int FormatVersion = 2;

            /// <summary>Maximum times a resolve retries when assignment versions change during hydration.</summary>
            public const int MaxHydrationAttempts = 3;

            /// <summary>Default maximum number of permission cache entries.</summary>
            public const int DefaultCapacity = 2000;

            /// <summary>Default absolute lifetime of a permission cache entry, in minutes.</summary>
            public const int DefaultAbsoluteExpirationMinutes = 5;

            /// <summary>Tenant configuration generation used until a later generation token exists.</summary>
            public const string DefaultTenantGeneration = "1";

            /// <summary>SQL Server rowversion token length in bytes.</summary>
            public const int RowVersionLength = AgencyRoles.RowVersionLength;
        }
    }

}
