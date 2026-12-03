namespace Insurancesys.web.Models
{
    /// <summary>Shared shape for policy form view models (basic + payment).</summary>
    public interface ICommonPolicyForm
    {
        /// <summary>Shared policy fields. Null when the posted row has no basic details.</summary>
        PolicyBasicDetailsViewModel? BasicDetails { get; set; }
        PolicyPaymentDetailsViewModel? PolicyPaymentDetails { get; set; }
    }
}
