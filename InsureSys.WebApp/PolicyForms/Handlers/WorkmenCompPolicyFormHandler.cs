using Insurancesys.web.Models;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain.PolicyForms;

namespace Insurancesys.web.PolicyForms.Handlers;

/// <summary>Workmen's Compensation form: common fields, one WC row, and payment.</summary>
public sealed class WorkmenCompPolicyFormHandler(
    PolicyFormPersistence persistence,
    IPolicyFormResolver policyFormResolver)
    : PolicyFormHandlerBase<WorkmenCompPolicyViewModel>(persistence, policyFormResolver)
{
    private readonly PolicyFormPersistence _persistence = persistence;

    /// <summary>Catalog key for a master row that uses the Workmen's Compensation template.</summary>
    public override string TemplateKey => PolicyFormCatalog.WorkmenCompensationKey;

    /// <inheritdoc />
    protected override List<WorkmenCompPolicyViewModel> GetList(PolicyDetailsViewModel model) =>
        model.WorkmenCompPolicies;

    /// <inheritdoc />
    protected override WorkmenCompPolicyViewModel CreateInstance(
        PolicyBasicDetailsViewModel basic,
        PolicyPaymentDetailsViewModel? payment)
    {
        return new WorkmenCompPolicyViewModel
        {
            BasicDetails = basic,
            RiskDetails = new WorkmenCompPolicyRiskDetailsViewModel(),
            PolicyPaymentDetails = payment
        };
    }

    /// <inheritdoc />
    public override async Task AppendLoadedPolicyAsync(PolicyDetailsViewModel model, PolicyFormLoadContext context)
    {
        var details = await _persistence.LoadWorkmenCompAsync(context.PolicyId);
        model.WorkmenCompPolicies.Add(new WorkmenCompPolicyViewModel
        {
            BasicDetails = context.BasicDetails,
            RiskDetails = details ?? new WorkmenCompPolicyRiskDetailsViewModel(),
            PolicyPaymentDetails = context.Payment
        });
    }

    /// <inheritdoc />
    protected override Task AfterSaveAsync(int policyId, WorkmenCompPolicyViewModel item, int? agencyId) =>
        _persistence.SaveWorkmenCompAsync(policyId, item.RiskDetails);
}
