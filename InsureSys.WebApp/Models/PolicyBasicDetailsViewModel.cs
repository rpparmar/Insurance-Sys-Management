using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Models
{
    public class PolicyBasicDetailsViewModel : IValidatableObject
    {
        public int PolicyId { get; set; }
        public int CustomerID { get; set; }
        public int InsuranceTypeID { get; set; }

        [Required(ErrorMessage ="Enter policy number")]
        public string PolicyNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select policy start date ")]
        public DateTime PolicyStartDate { get; set; }

        [Required(ErrorMessage = "Select policy due date ")]
        public DateTime PolicyDueDate { get; set; }

        /// <summary>Optional policy term in whole years. Empty remains valid.</summary>
        [Range(1, 100, ErrorMessage = "Policy term must be whole years from 1 to 100.")]
        public int? PolicyTermYears { get; set; }

        /// <summary>Optional premium payment term in whole years. Empty remains valid.</summary>
        [Range(1, 100, ErrorMessage = "Premium payment term must be whole years from 1 to 100.")]
        public int? PremiumPaymentTermYears { get; set; }

        /// <summary>Selected insurer. Matches <c>CompanyMaster.CompanyID</c>.</summary>
        [Required(ErrorMessage = "Select insurer")]
        public int? Company { get; set; }

        /// <summary>Populated server-side for Insurer dropdown; not posted.</summary>
        [BindNever]
        public List<SelectListItem>? CompanySelectList { get; set; }

        [Required]
        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(0.01, 10000000.00)]
        public decimal? GrosssPremium { get; set; }

        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(0, 10000000.00)]
        public decimal? NetPremium { get; set; }

        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(0, 10000000.00)]
        public decimal? ODPremium { get; set; }

        [RegularExpression(@"^\d+(\.\d{1,2})?$")]
        [Range(0, 10000000.00)]
        public decimal? NCB { get; set; }        
        public string? Dealer { get; set; }
        public string? SM { get; set; }

        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }

        /// <summary>
        /// When both terms are entered, the premium payment term cannot exceed the policy term.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (PolicyTermYears.HasValue
                && PremiumPaymentTermYears.HasValue
                && PremiumPaymentTermYears.Value > PolicyTermYears.Value)
            {
                yield return new ValidationResult(
                    "Premium payment term cannot be longer than the policy term.",
                    new[] { nameof(PremiumPaymentTermYears) });
            }
        }
    }
}
