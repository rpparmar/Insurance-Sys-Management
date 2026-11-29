using System.Collections.Immutable;
using System.Data;
using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database.Interface;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>
/// Reads the three dashboard review grids through the current request's tenant connection.
/// </summary>
public sealed class DashboardReviewGridRepository : IDashboardReviewGridService
{
    #region Fields & Constants

    private readonly IAdoNetDBContext _dbcontext;

    #endregion

    #region Constructor

    /// <summary>Creates the grid repository for the current request's tenant connection.</summary>
    public DashboardReviewGridRepository(IAdoNetDBContext dbcontext)
    {
        _dbcontext = dbcontext;
    }

    #endregion

    #region Public Methods

    /// <summary>Returns policies due in the next 30 days for the dashboard policy grid.</summary>
    public async Task<DataSet> GetPolicyRenewalsAsync(ImmutableDictionary<string, object> parameters)
    {
        return await _dbcontext
            .GetDataSetAsync(parameters, CommandType.StoredProcedure, "Dashboard_PolicyRenewals_GetAll")
            .ConfigureAwait(false);
    }

    /// <summary>Returns anniversaries in the next 7 days for the dashboard anniversary grid.</summary>
    public async Task<DataSet> GetAnniversariesAsync(ImmutableDictionary<string, object> parameters)
    {
        return await _dbcontext
            .GetDataSetAsync(parameters, CommandType.StoredProcedure, "Dashboard_Anniversaries_GetAll")
            .ConfigureAwait(false);
    }

    /// <summary>Returns birthdays in the next 7 days for the dashboard birthday grid.</summary>
    public async Task<DataSet> GetBirthdaysAsync(ImmutableDictionary<string, object> parameters)
    {
        return await _dbcontext
            .GetDataSetAsync(parameters, CommandType.StoredProcedure, "Dashboard_Birthdays_GetAll")
            .ConfigureAwait(false);
    }

    #endregion
}
