using Insurancesys.web.Models;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.PolicyForms;

namespace Insurancesys.web.PolicyForms.Handlers;

/// <summary>Burglary form: common fields and payment.</summary>
public sealed class BurglaryPolicyFormHandler(
    PolicyFormPersistence persistence,
    IPolicyFormResolver policyFormResolver)
    : PolicyFormHandlerBase<BurglaryPolicyViewModel>(persistence, policyFormResolver)
{
    /// <summary>Catalog key for a master row that uses the Burglary template.</summary>
    public override string TemplateKey => PolicyFormCatalog.BurglaryKey;

    /// <inheritdoc />
    protected override List<BurglaryPolicyViewModel> GetList(PolicyDetailsViewModel model) =>
        model.BurglaryPolicies;

    /// <inheritdoc />
    protected override BurglaryPolicyViewModel CreateInstance(
        PolicyBasicDetailsViewModel basic,
        PolicyPaymentDetailsViewModel? payment)
    {
        return new BurglaryPolicyViewModel
        {
            BasicDetails = basic,
            PolicyPaymentDetails = payment
        };
    }
}
