namespace Insurancesys.web.Models
{
    /// <summary>
    /// Fire policy form: common details, one Fire risk row, and payment.
    /// </summary>
    public class FirePolicyViewModel : ICommonPolicyForm
    {
        /// <summary>Shared policy number, dates, premiums, and insurer. The handler or model binder assigns this before render.</summary>
        public PolicyBasicDetailsViewModel BasicDetails { get; set; } = null!;

        /// <summary>Fire premises and sum-insured fields. Empty when the policy has no risk row yet.</summary>
        public FirePolicyRiskDetailsViewModel RiskDetails { get; set; } = new();

        /// <summary>Payment rows posted with this fire policy.</summary>
        public PolicyPaymentDetailsViewModel? PolicyPaymentDetails { get; set; }
    }
}
