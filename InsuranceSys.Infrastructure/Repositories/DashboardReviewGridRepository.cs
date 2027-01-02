using System.Collections.Immutable;
using System.Data;
using InsuranceSys.Application;
using InsuranceSys.Application.Interface;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.Data.SqlClient;

namespace InsuranceSys.Infrastructure.Repositories;

/// <summary>
/// Reads the dashboard review grids and today's lead follow-ups through the current request's tenant connection.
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

    /// <summary>Returns the combined birthday and anniversary grid for the next 7 days.</summary>
    public async Task<DataSet> GetOccasionsAsync(ImmutableDictionary<string, object> parameters)
    {
        try
        {
            return await _dbcontext
                .GetDataSetAsync(parameters, CommandType.StoredProcedure, "Dashboard_Occasions_GetAll")
                .ConfigureAwait(false);
        }
        catch (SqlException ex) when (ex.Number == 8144)
        {
            throw new TenantSchemaMismatchException("Dashboard_Occasions_GetAll", ex);
        }
    }

    /// <summary>Returns leads whose next follow-up falls on the Kolkata as-of date.</summary>
    public async Task<DataSet> GetLeadFollowUpsAsync(ImmutableDictionary<string, object> parameters)
    {
        return await _dbcontext
            .GetDataSetAsync(parameters, CommandType.StoredProcedure, "Dashboard_LeadFollowUps_GetAll")
            .ConfigureAwait(false);
    }

    #endregion
}
