namespace Insurancesys.web.Models
{
    /// <summary>
    /// Fire policy form: common details and payment, with no product-specific fields yet.
    /// </summary>
    public class FirePolicyViewModel : ICommonPolicyForm
    {
        /// <summary>Shared policy number, dates, premiums, and insurer. The handler or model binder assigns this before render.</summary>
        public PolicyBasicDetailsViewModel BasicDetails { get; set; } = null!;

        /// <summary>Payment rows posted with this fire policy.</summary>
        public PolicyPaymentDetailsViewModel? PolicyPaymentDetails { get; set; }
    }
}
