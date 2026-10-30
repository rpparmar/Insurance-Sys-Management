namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// Keen icon rendered by the stat card partial.
/// Markup stays in the view so the model never carries raw SVG.
/// </summary>
public enum StatCardIcon
{
    Clients = 0,
    Policies = 1,
    ExpiredPolicies = 2,
    DuePolicies = 3
}
