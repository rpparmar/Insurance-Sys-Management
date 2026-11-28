using System.ComponentModel.DataAnnotations;
using Insurancesys.web.Helper;

namespace Insurancesys.web.Models
{
    /// <summary>Rejects an occupancy value that is not one of the workbook codes.</summary>
    public sealed class OccupancyTypeCodeAttribute : ValidationAttribute
    {
        /// <summary>Uses the same empty-is-valid rule as vehicle fuel, so [Required] owns the missing-value message.</summary>
        public OccupancyTypeCodeAttribute() : base("Invalid occupancy type.") { }

        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            return value is not string s || FireBurglaryPolicyDropdowns.IsValidOccupancyTypeCode(s);
        }
    }

    /// <summary>Rejects a construction-class value that is not one of the workbook codes.</summary>
    public sealed class ConstructionClassCodeAttribute : ValidationAttribute
    {
        /// <summary>Uses the same empty-is-valid rule as vehicle fuel, so [Required] owns the missing-value message.</summary>
        public ConstructionClassCodeAttribute() : base("Invalid construction class.") { }

        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            return value is not string s || FireBurglaryPolicyDropdowns.IsValidConstructionClassCode(s);
        }
    }

    /// <summary>Rejects a fire valuation value that is not one of the workbook codes.</summary>
    public sealed class BasisOfValuationCodeAttribute : ValidationAttribute
    {
        /// <summary>Uses the same empty-is-valid rule as vehicle fuel, so [Required] owns the missing-value message.</summary>
        public BasisOfValuationCodeAttribute() : base("Invalid basis of valuation.") { }

        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            return value is not string s || FireBurglaryPolicyDropdowns.IsValidBasisOfValuationCode(s);
        }
    }

    /// <summary>Rejects a burglary coverage value that is not one of the workbook codes.</summary>
    public sealed class CoverageBasisCodeAttribute : ValidationAttribute
    {
        /// <summary>Uses the same empty-is-valid rule as vehicle fuel, so [Required] owns the missing-value message.</summary>
        public CoverageBasisCodeAttribute() : base("Invalid coverage basis.") { }

        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            return value is not string s || FireBurglaryPolicyDropdowns.IsValidCoverageBasisCode(s);
        }
    }
}
