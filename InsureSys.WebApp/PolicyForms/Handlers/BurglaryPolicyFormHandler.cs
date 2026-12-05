using Insurancesys.web.Models;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.PolicyForms;

namespace Insurancesys.web.PolicyForms.Handlers;

/// <summary>Burglary form: common fields, one Burglary risk row, and payment.</summary>
public sealed class BurglaryPolicyFormHandler(
    PolicyFormPersistence persistence,
    IPolicyFormResolver policyFormResolver)
    : PolicyFormHandlerBase<BurglaryPolicyViewModel>(persistence, policyFormResolver)
{
    private readonly PolicyFormPersistence _persistence = persistence;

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
            RiskDetails = new BurglaryPolicyRiskDetailsViewModel(),
            PolicyPaymentDetails = payment
        };
    }

    /// <inheritdoc />
    public override async Task AppendLoadedPolicyAsync(PolicyDetailsViewModel model, PolicyFormLoadContext context)
    {
        var risk = await _persistence.LoadBurglaryRiskAsync(context.PolicyId);
        model.BurglaryPolicies.Add(new BurglaryPolicyViewModel
        {
            BasicDetails = context.BasicDetails,
            RiskDetails = risk ?? new BurglaryPolicyRiskDetailsViewModel(),
            PolicyPaymentDetails = context.Payment
        });
    }

    /// <inheritdoc />
    protected override Task AfterSaveAsync(int policyId, BurglaryPolicyViewModel item, int? agencyId) =>
        _persistence.SaveBurglaryRiskAsync(policyId, item.RiskDetails);
}
