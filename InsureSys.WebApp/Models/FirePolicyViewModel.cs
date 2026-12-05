namespace Insurancesys.web.Models
{
    /// <summary>
    /// Fire policy form: common details, one Fire risk row, and payment.
    /// </summary>
    public class FirePolicyViewModel : ICommonPolicyForm
    {
        /// <summary>Shared policy number, dates, premiums, and insurer. Null when the posted row has no basic details.</summary>
        public PolicyBasicDetailsViewModel? BasicDetails { get; set; }

        /// <summary>Fire premises and sum-insured fields. Empty when the policy has no risk row yet.</summary>
        public FirePolicyRiskDetailsViewModel RiskDetails { get; set; } = new();

        /// <summary>Payment rows posted with this fire policy.</summary>
        public PolicyPaymentDetailsViewModel? PolicyPaymentDetails { get; set; }
    }
}
