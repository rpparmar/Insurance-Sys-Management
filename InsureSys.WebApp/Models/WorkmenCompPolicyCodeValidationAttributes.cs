using System.ComponentModel.DataAnnotations;
using Insurancesys.web.Helper;

namespace Insurancesys.web.Models
{
    /// <summary>Rejects a policy-basis value that is not one of the Workmen's Compensation codes.</summary>
    public sealed class PolicyBasisCodeAttribute : ValidationAttribute
    {
        /// <summary>Uses the same empty-is-valid rule as vehicle fuel, so [Required] owns the missing-value message.</summary>
        public PolicyBasisCodeAttribute() : base("Invalid policy basis.") { }

        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            return value is not string s || WorkmenCompPolicyDropdowns.IsValidPolicyBasisCode(s);
        }
    }
}
