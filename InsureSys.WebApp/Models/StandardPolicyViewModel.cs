namespace Insurancesys.web.Models
{
    /// <summary>Policies that use the Standard form template (common + payment partial).</summary>
    public class StandardPolicyViewModel : ICommonPolicyForm
    {
        /// <summary>Shared policy fields. Null when the posted row has no basic details.</summary>
        public PolicyBasicDetailsViewModel? BasicDetails { get; set; }
        public PolicyPaymentDetailsViewModel? PolicyPaymentDetails { get; set; }
    }
}
