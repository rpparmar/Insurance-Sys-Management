using Insurancesys.web.Models;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.PolicyForms;

namespace Insurancesys.web.PolicyForms.Handlers;

/// <summary>Fire form: common fields and payment.</summary>
public sealed class FirePolicyFormHandler(
    PolicyFormPersistence persistence,
    IPolicyFormResolver policyFormResolver)
    : PolicyFormHandlerBase<FirePolicyViewModel>(persistence, policyFormResolver)
{
    /// <summary>Catalog key for a master row that uses the Fire template.</summary>
    public override string TemplateKey => PolicyFormCatalog.FireKey;

    /// <inheritdoc />
    protected override List<FirePolicyViewModel> GetList(PolicyDetailsViewModel model) =>
        model.FirePolicies;

    /// <inheritdoc />
    protected override FirePolicyViewModel CreateInstance(
        PolicyBasicDetailsViewModel basic,
        PolicyPaymentDetailsViewModel? payment)
    {
        return new FirePolicyViewModel
        {
            BasicDetails = basic,
            PolicyPaymentDetails = payment
        };
    }
}
