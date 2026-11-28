using System.ComponentModel.DataAnnotations;
using Insurancesys.web.Models.Enums;

namespace Insurancesys.web.Models
{
    /// <summary>
    /// Burglary risk fields from the workbook, posted as BurglaryPolicies[index].RiskDetails and stored on BurglaryPolicyRiskDetails.
    /// </summary>
    public class BurglaryPolicyRiskDetailsViewModel : IValidatableObject
    {
        /// <summary>Identity of the saved Burglary risk row. Zero until the first save.</summary>
        public int BurglaryPolicyRiskDetailsId { get; set; }

        /// <summary>Exact physical risk location, often different from the customer billing address.</summary>
        [Required(ErrorMessage = "Enter premises address")]
        [StringLength(500, ErrorMessage = "Premises address cannot exceed 500 characters.")]
        public string PremisesAddress { get; set; } = string.Empty;

        /// <summary>City of the risk location, used for regional rating and reporting.</summary>
        [Required(ErrorMessage = "Enter premises city")]
        [StringLength(100, ErrorMessage = "Premises city cannot exceed 100 characters.")]
        public string PremisesCity { get; set; } = string.Empty;

        /// <summary>PIN code of the risk location, used to track exposure.</summary>
        [Required(ErrorMessage = "Enter premises pin code")]
        [StringLength(10, ErrorMessage = "Premises pin code cannot exceed 10 characters.")]
        public string PremisesPinCode { get; set; } = string.Empty;

        /// <summary>How the premises are used. Stored as an occupancy code.</summary>
        [Required(ErrorMessage = "Select occupancy type")]
        [OccupancyTypeCode]
        [StringLength(50)]
        public string OccupancyType { get; set; } = string.Empty;

        /// <summary>Structural class of the premises. Stored as a construction code.</summary>
        [Required(ErrorMessage = "Select construction class")]
        [ConstructionClassCode]
        [StringLength(50)]
        public string ConstructionClass { get; set; } = string.Empty;

        /// <summary>Age of the building in years. Optional on the workbook.</summary>
        public int? BuildingAgeYears { get; set; }

        /// <summary>Floor of the risk location. Optional on the workbook.</summary>
        [StringLength(20, ErrorMessage = "Floor number cannot exceed 20 characters.")]
        public string? FloorNumber { get; set; }

        /// <summary>Lender when the property or stock is financed. Optional because the workbook has no financed flag.</summary>
        [StringLength(150, ErrorMessage = "Hypothecation bank cannot exceed 150 characters.")]
        public string? HypothecationBank { get; set; }

        /// <summary>Whether the client had a fire or burglary claim in recent years.</summary>
        public bool PreviousLossHistory { get; set; }

        /// <summary>Claim amounts, dates, and corrective actions. Required only when previous loss history is set.</summary>
        [StringLength(500, ErrorMessage = "Previous loss details cannot exceed 500 characters.")]
        public string? PreviousLossDetails { get; set; }

        /// <summary>Excess borne by the insured per claim.</summary>
        [Required(ErrorMessage = "Enter deductible amount")]
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? DeductibleAmount { get; set; }

        /// <summary>Full value or first loss. Stored as a coverage code.</summary>
        [Required(ErrorMessage = "Select coverage basis")]
        [CoverageBasisCode]
        [StringLength(30)]
        public string CoverageBasis { get; set; } = string.Empty;

        /// <summary>Percentage insured when coverage is first loss. Required only for that basis.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(0, 999.99, ErrorMessage = "Value must be between 0 and 999.99")]
        public decimal? FirstLossPercentage { get; set; }

        /// <summary>Limit for stock stolen in a break-in.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? StockInTradeSumInsured { get; set; }

        /// <summary>Sub-limit for cash locked in a safe.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? CashInSafeSumInsured { get; set; }

        /// <summary>Cover for cash carried between the premises and the bank. Optional on the workbook.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? CashInTransitSumInsured { get; set; }

        /// <summary>Physical barriers required as policy warranties.</summary>
        [Required(ErrorMessage = "Enter physical security measures")]
        [StringLength(250, ErrorMessage = "Physical security measures cannot exceed 250 characters.")]
        public string PhysicalSecurityMeasures { get; set; } = string.Empty;

        /// <summary>Surveillance and alarm systems. Optional on the workbook.</summary>
        [StringLength(250, ErrorMessage = "Electronic security systems cannot exceed 250 characters.")]
        public string? ElectronicSecuritySystems { get; set; }

        /// <summary>Whether a watchman is present around the clock.</summary>
        public bool Has24x7SecurityGuard { get; set; }

        /// <summary>Brand and model of the safe. Required only when cash in safe is greater than zero.</summary>
        [StringLength(100, ErrorMessage = "Safe make and model cannot exceed 100 characters.")]
        public string? SafeMakeAndModel { get; set; }

        /// <summary>Maximum consecutive days the premises may stay closed before cover suspends.</summary>
        [Required(ErrorMessage = "Enter max unoccupancy days")]
        public int? MaxUnoccupancyDays { get; set; }

        /// <summary>Rider for theft without forcible entry.</summary>
        public bool IncludeTheftExtension { get; set; }

        /// <summary>Riot, strike, and malicious damage rider.</summary>
        public bool IncludeRSMD { get; set; }

        /// <summary>
        /// Applies workbook conditions that are not single-field required flags: prior-loss detail, first-loss percentage, safe details, and at least one sum insured.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (PreviousLossHistory && string.IsNullOrWhiteSpace(PreviousLossDetails))
            {
                yield return new ValidationResult(
                    "Enter previous loss details",
                    new[] { nameof(PreviousLossDetails) });
            }

            if (string.Equals(CoverageBasis, nameof(BurglaryCoverageBasisCode.FirstLoss), StringComparison.OrdinalIgnoreCase)
                && FirstLossPercentage is null)
            {
                yield return new ValidationResult(
                    "Enter first loss percentage",
                    new[] { nameof(FirstLossPercentage) });
            }

            if (CashInSafeSumInsured is > 0 && string.IsNullOrWhiteSpace(SafeMakeAndModel))
            {
                yield return new ValidationResult(
                    "Enter safe make and model",
                    new[] { nameof(SafeMakeAndModel) });
            }

            var hasSumInsured = StockInTradeSumInsured is > 0 || CashInSafeSumInsured is > 0;
            if (!hasSumInsured)
            {
                yield return new ValidationResult(
                    "Enter at least one sum insured greater than 0",
                    new[] { nameof(StockInTradeSumInsured), nameof(CashInSafeSumInsured) });
            }
        }
    }
}
