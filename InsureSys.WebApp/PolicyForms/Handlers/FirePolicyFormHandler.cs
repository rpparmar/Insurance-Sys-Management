using Insurancesys.web.Models;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.PolicyForms;

namespace Insurancesys.web.PolicyForms.Handlers;

/// <summary>Fire form: common fields, one Fire risk row, and payment.</summary>
public sealed class FirePolicyFormHandler(
    PolicyFormPersistence persistence,
    IPolicyFormResolver policyFormResolver)
    : PolicyFormHandlerBase<FirePolicyViewModel>(persistence, policyFormResolver)
{
    private readonly PolicyFormPersistence _persistence = persistence;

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
            RiskDetails = new FirePolicyRiskDetailsViewModel(),
            PolicyPaymentDetails = payment
        };
    }

    /// <inheritdoc />
    public override async Task AppendLoadedPolicyAsync(PolicyDetailsViewModel model, PolicyFormLoadContext context)
    {
        var risk = await _persistence.LoadFireRiskAsync(context.PolicyId);
        model.FirePolicies.Add(new FirePolicyViewModel
        {
            BasicDetails = context.BasicDetails,
            RiskDetails = risk ?? new FirePolicyRiskDetailsViewModel(),
            PolicyPaymentDetails = context.Payment
        });
    }

    /// <inheritdoc />
    protected override Task AfterSaveAsync(int policyId, FirePolicyViewModel item, int? agencyId) =>
        _persistence.SaveFireRiskAsync(policyId, item.RiskDetails);
}
