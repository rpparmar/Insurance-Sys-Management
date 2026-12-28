using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    /// <summary>
    /// Workmen's Compensation fields posted as WorkmenCompPolicies[index].RiskDetails and stored on PolicyWorkmenCompDetails.
    /// </summary>
    public class WorkmenCompPolicyRiskDetailsViewModel : IValidatableObject
    {
        /// <summary>Identity of the saved Workmen's Compensation row. Zero until the first save.</summary>
        public int PolicyWorkmenCompDetailsId { get; set; }

        /// <summary>Nature of the insured business. Free text, not a coded list.</summary>
        [Required(ErrorMessage = "Enter business nature")]
        [StringLength(150, ErrorMessage = "Business nature cannot exceed 150 characters.")]
        public string BusinessNature { get; set; } = string.Empty;

        /// <summary>Address of the work site covered by the policy.</summary>
        [Required(ErrorMessage = "Enter work site address")]
        [StringLength(500, ErrorMessage = "Work site address cannot exceed 500 characters.")]
        public string WorkSiteAddress { get; set; } = string.Empty;

        /// <summary>Named Basis or Unnamed Basis. Stored as the enum name.</summary>
        [Required(ErrorMessage = "Select policy basis")]
        [PolicyBasisCode]
        [StringLength(30)]
        public string PolicyBasis { get; set; } = string.Empty;

        /// <summary>Number of skilled workers covered.</summary>
        [Required(ErrorMessage = "Enter skilled worker count")]
        [Range(0, int.MaxValue, ErrorMessage = "Enter a whole number of 0 or more")]
        public int? SkilledWorkerCount { get; set; }

        /// <summary>Annual wages paid to skilled workers.</summary>
        [Required(ErrorMessage = "Enter skilled annual wages")]
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Amount is too large")]
        public decimal? SkilledAnnualWages { get; set; }

        /// <summary>Number of unskilled workers covered.</summary>
        [Required(ErrorMessage = "Enter unskilled worker count")]
        [Range(0, int.MaxValue, ErrorMessage = "Enter a whole number of 0 or more")]
        public int? UnskilledWorkerCount { get; set; }

        /// <summary>Annual wages paid to unskilled workers.</summary>
        [Required(ErrorMessage = "Enter unskilled annual wages")]
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Amount is too large")]
        public decimal? UnskilledAnnualWages { get; set; }

        /// <summary>Number of clerical staff covered. Optional.</summary>
        [Range(0, int.MaxValue, ErrorMessage = "Enter a whole number of 0 or more")]
        public int? ClericalStaffCount { get; set; }

        /// <summary>Annual wages paid to clerical staff. Optional.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Amount is too large")]
        public decimal? ClericalAnnualWages { get; set; }

        /// <summary>Whether contract workers are included. An unchecked box posts false.</summary>
        public bool IncludesContractWorkers { get; set; }

        /// <summary>Contractor name. Required only when contract workers are included.</summary>
        [StringLength(200, ErrorMessage = "Contractor name cannot exceed 200 characters.")]
        public string? ContractorName { get; set; }

        /// <summary>Medical extension limit. Optional.</summary>
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "Amount is too large")]
        public decimal? MedicalExtensionLimit { get; set; }

        /// <summary>Whether occupational disease cover is included. An unchecked box posts false.</summary>
        public bool IncludeOccupationalDisease { get; set; }

        /// <summary>Whether compressed-air and terrorism cover is included. An unchecked box posts false.</summary>
        public bool IncludeCompressedAirTerrorism { get; set; }

        /// <summary>
        /// Requires a contractor name only when contract workers are included.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (IncludesContractWorkers && string.IsNullOrWhiteSpace(ContractorName))
            {
                yield return new ValidationResult(
                    "Enter contractor name",
                    new[] { nameof(ContractorName) });
            }
        }
    }
}
