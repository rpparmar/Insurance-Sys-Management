using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    /// <summary>
    /// Fire risk fields from the workbook, posted as FirePolicies[index].RiskDetails and stored on FirePolicyRiskDetails.
    /// </summary>
    public class FirePolicyRiskDetailsViewModel : IValidatableObject
    {
        /// <summary>Identity of the saved Fire risk row. Zero until the first save.</summary>
        public int FirePolicyRiskDetailsId { get; set; }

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

        /// <summary>How fire claims are settled. Stored as a valuation code.</summary>
        [Required(ErrorMessage = "Select basis of valuation")]
        [BasisOfValuationCode]
        [StringLength(30)]
        public string BasisOfValuation { get; set; } = string.Empty;

        /// <summary>Sum insured for the structure, plinth, and foundation.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? BuildingSumInsured { get; set; }

        /// <summary>Sum insured for fixed machinery and electrical plant.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? PlantMachinerySumInsured { get; set; }

        /// <summary>Sum insured for stock held on the premises.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? StockSumInsured { get; set; }

        /// <summary>Sum insured for fit-outs, workstations, and office equipment.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        public decimal? FurnitureFixturesSumInsured { get; set; }

        /// <summary>Whether flammable or explosive goods are stored.</summary>
        public bool HasHazardousGoods { get; set; }

        /// <summary>Chemicals and quantities stored. Required only when hazardous goods are present.</summary>
        [StringLength(300, ErrorMessage = "Hazardous goods description cannot exceed 300 characters.")]
        public string? HazardousGoodsDescription { get; set; }

        /// <summary>Active fire safety installations on the premises. Optional on the workbook.</summary>
        [StringLength(250, ErrorMessage = "Fire protection measures cannot exceed 250 characters.")]
        public string? FireProtectionMeasures { get; set; }

        /// <summary>Whether a valid fire NOC is held. Optional on the workbook.</summary>
        public bool HasValidFireNOC { get; set; }

        /// <summary>Distance to the nearest fire station, in kilometres. Optional on the workbook.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(0, 999.99, ErrorMessage = "Value must be between 0 and 999.99")]
        public decimal? DistanceToFireStationKm { get; set; }

        /// <summary>Whether stock cover floats across locations under one sum insured.</summary>
        public bool IsFloaterPolicy { get; set; }

        /// <summary>Storm, tempest, flood, and inundation rider.</summary>
        public bool IncludeSTFI { get; set; }

        /// <summary>Earthquake rider.</summary>
        public bool IncludeEarthquake { get; set; }

        /// <summary>Terrorism rider.</summary>
        public bool IncludeTerrorism { get; set; }

        /// <summary>
        /// Applies workbook conditions that are not single-field required flags: prior-loss detail, hazardous-goods detail, and at least one sum insured.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (PreviousLossHistory && string.IsNullOrWhiteSpace(PreviousLossDetails))
            {
                yield return new ValidationResult(
                    "Enter previous loss details",
                    new[] { nameof(PreviousLossDetails) });
            }

            if (HasHazardousGoods && string.IsNullOrWhiteSpace(HazardousGoodsDescription))
            {
                yield return new ValidationResult(
                    "Enter hazardous goods description",
                    new[] { nameof(HazardousGoodsDescription) });
            }

            var hasSumInsured = BuildingSumInsured is > 0
                || PlantMachinerySumInsured is > 0
                || StockSumInsured is > 0
                || FurnitureFixturesSumInsured is > 0;
            if (!hasSumInsured)
            {
                yield return new ValidationResult(
                    "Enter at least one sum insured greater than 0",
                    new[]
                    {
                        nameof(BuildingSumInsured),
                        nameof(PlantMachinerySumInsured),
                        nameof(StockSumInsured),
                        nameof(FurnitureFixturesSumInsured)
                    });
            }
        }
    }
}
