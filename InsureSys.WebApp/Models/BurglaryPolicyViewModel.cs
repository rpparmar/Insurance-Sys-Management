namespace Insurancesys.web.Models
{
    /// <summary>
    /// Burglary policy form: common details, one Burglary risk row, and payment.
    /// </summary>
    public class BurglaryPolicyViewModel : ICommonPolicyForm
    {
        /// <summary>Shared policy number, dates, premiums, and insurer. The handler or model binder assigns this before render.</summary>
        public PolicyBasicDetailsViewModel BasicDetails { get; set; } = null!;

        /// <summary>Burglary premises and cover fields. Empty when the policy has no risk row yet.</summary>
        public BurglaryPolicyRiskDetailsViewModel RiskDetails { get; set; } = new();

        /// <summary>Payment rows posted with this burglary policy.</summary>
        public PolicyPaymentDetailsViewModel? PolicyPaymentDetails { get; set; }
    }
}
