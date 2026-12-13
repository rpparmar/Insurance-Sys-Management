using System.Collections.Immutable;
using System.Data;

namespace InsuranceSys.Application.Interface;

/// <summary>
/// Reads the dashboard review grids from the signed-in agency's tenant database.
/// </summary>
public interface IDashboardReviewGridService
{
    /// <summary>Returns policies due in the next 30 days for the dashboard policy grid.</summary>
    Task<DataSet> GetPolicyRenewalsAsync(ImmutableDictionary<string, object> parameters);

    /// <summary>Returns the combined birthday and anniversary grid for the next 7 days.</summary>
    Task<DataSet> GetOccasionsAsync(ImmutableDictionary<string, object> parameters);
}
