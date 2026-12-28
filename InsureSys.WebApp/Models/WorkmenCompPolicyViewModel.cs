namespace Insurancesys.web.Models
{
    /// <summary>
    /// Workmen's Compensation policy form: common details, one WC row, and payment.
    /// </summary>
    public class WorkmenCompPolicyViewModel : ICommonPolicyForm
    {
        /// <summary>Shared policy number, dates, premiums, and insurer. Null when the posted row has no basic details.</summary>
        public PolicyBasicDetailsViewModel? BasicDetails { get; set; }

        /// <summary>Workmen's Compensation product fields. Empty when the policy has no child row yet.</summary>
        public WorkmenCompPolicyRiskDetailsViewModel RiskDetails { get; set; } = new();

        /// <summary>Payment rows posted with this Workmen's Compensation policy.</summary>
        public PolicyPaymentDetailsViewModel? PolicyPaymentDetails { get; set; }
    }
}
