using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models.Enums
{
    /// <summary>Stored Workmen's Compensation policy-basis codes. Labels are the form wording.</summary>
    public enum WorkmenCompPolicyBasisCode
    {
        /// <summary>Cover is written on a named-worker basis.</summary>
        [Display(Name = "Named Basis")]
        NamedBasis,

        /// <summary>Cover is written on an unnamed-worker basis.</summary>
        [Display(Name = "Unnamed Basis")]
        UnnamedBasis
    }
}
