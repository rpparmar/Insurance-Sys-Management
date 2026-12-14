-- Creates dbo.Dashboard_Overview_Get when that procedure is missing.
-- Tile counts and six-month gross premium for the executive dashboard.
-- Safe to re-run. Do not edit InsureSysManagement_Default.bak.

if object_ID('[dbo].[Dashboard_Overview_Get]') is null
begin
exec('
CREATE PROCEDURE [dbo].[Dashboard_Overview_Get]
	@AsOfDate date,
	@MonthStart date,
	@NextMonthStart date,
	@RangeStart date,
	@RangeEnd date,
	@DueWindowDays int
AS
BEGIN
	SET NOCOUNT ON;

	-- Tile counts and six-month gross premium for the signed-in agency.
	-- DuePolicies uses the same due window as Dashboard_PolicyRenewals_GetAll with an empty search.
	-- No AgencyId parameter. This procedure reads only the current tenant database.
	IF OBJECT_ID(N''tempdb..#ActivePolicies'') IS NOT NULL
		DROP TABLE #ActivePolicies;

	SELECT
		pd.PolicyID,
		CAST(pd.PolicyStartDate AS date) AS PolicyStartDate,
		CAST(pd.PolicyDueDate AS date) AS PolicyDueDate,
		pd.GrosssPremium,
		pd.InsuranceTypeID,
		pd.Company
	INTO #ActivePolicies
	FROM dbo.PolicyDetails AS pd
	INNER JOIN dbo.CustomersInfo AS c ON c.CustomerID = pd.CustomerID
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND ISNULL(pd.IsActive, 0) = 1
		AND ISNULL(pd.IsDeleted, 0) = 0;

	SELECT
		(
			SELECT COUNT(*)
			FROM dbo.CustomersInfo AS c
			WHERE ISNULL(c.IsActive, 0) = 1
				AND ISNULL(c.IsDeleted, 0) = 0
		) AS TotalClients,
		(
			SELECT COUNT(*)
			FROM dbo.CustomersInfo AS c
			WHERE ISNULL(c.IsActive, 0) = 1
				AND ISNULL(c.IsDeleted, 0) = 0
				AND c.CreatedOn >= @MonthStart
				AND c.CreatedOn < @NextMonthStart
		) AS ClientsAddedThisMonth,
		(SELECT COUNT(*) FROM #ActivePolicies) AS TotalPolicies,
		(
			SELECT COUNT(*)
			FROM #ActivePolicies
			WHERE PolicyStartDate >= @MonthStart
				AND PolicyStartDate < @NextMonthStart
		) AS PoliciesStartedThisMonth,
		(
			SELECT COUNT(*)
			FROM #ActivePolicies
			WHERE PolicyDueDate < @AsOfDate
		) AS ExpiredPolicies,
		(
			SELECT COUNT(*)
			FROM #ActivePolicies
			WHERE PolicyDueDate >= @AsOfDate
				AND PolicyDueDate <= DATEADD(day, @DueWindowDays, @AsOfDate)
		) AS DuePolicies;

	SELECT
		DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1) AS MonthStart,
		CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150)) AS SeriesName,
		CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium
	FROM #ActivePolicies AS ap
	INNER JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = ap.InsuranceTypeID
	WHERE ap.PolicyStartDate >= @RangeStart
		AND ap.PolicyStartDate < @RangeEnd
		AND NULLIF(LTRIM(RTRIM(it.InsuranceType)), N'''') IS NOT NULL
	GROUP BY
		DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1),
		CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150))
	HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;

	SELECT
		DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1) AS MonthStart,
		CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100)) AS SeriesName,
		CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium
	FROM #ActivePolicies AS ap
	INNER JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = ap.Company
	WHERE ap.PolicyStartDate >= @RangeStart
		AND ap.PolicyStartDate < @RangeEnd
		AND NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''') IS NOT NULL
	GROUP BY
		DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1),
		CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100))
	HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;

	DROP TABLE #ActivePolicies;
END

')
END
