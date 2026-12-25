-- Adds dashboard sales-chart period data and today's lead follow-ups.
-- Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_LeadManagement_NextFollowUpDate'
      AND object_id = OBJECT_ID(N'dbo.LeadManagement')
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_LeadManagement_NextFollowUpDate]
        ON [dbo].[LeadManagement] ([NextFollowUpDate] ASC);
END
GO

if object_ID('[dbo].[Dashboard_SalesChart_Get]') is null
begin
exec('
CREATE PROCEDURE [dbo].[Dashboard_SalesChart_Get]
	@RangeStart date,
	@RangeEnd date,
	@Granularity nvarchar(5)
AS
BEGIN
	SET NOCOUNT ON;

	-- Gross premium by insurance type and by company for one dashboard chart period.
	-- Anything other than Day is treated as Month. No dynamic SQL.
	-- No AgencyId parameter. This procedure reads only the current tenant database.
	DECLARE @UseDay bit = CASE WHEN @Granularity = N''Day'' THEN 1 ELSE 0 END;

	IF OBJECT_ID(N''tempdb..#ActivePolicies'') IS NOT NULL
		DROP TABLE #ActivePolicies;

	SELECT
		CAST(pd.PolicyStartDate AS date) AS PolicyStartDate,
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
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END AS BucketStart,
		CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150)) AS SeriesName,
		CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium
	FROM #ActivePolicies AS ap
	INNER JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = ap.InsuranceTypeID
	WHERE ap.PolicyStartDate >= @RangeStart
		AND ap.PolicyStartDate < @RangeEnd
		AND NULLIF(LTRIM(RTRIM(it.InsuranceType)), N'''') IS NOT NULL
	GROUP BY
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END,
		CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150))
	HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;

	SELECT
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END AS BucketStart,
		CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100)) AS SeriesName,
		CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium
	FROM #ActivePolicies AS ap
	INNER JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = ap.Company
	WHERE ap.PolicyStartDate >= @RangeStart
		AND ap.PolicyStartDate < @RangeEnd
		AND NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''') IS NOT NULL
	GROUP BY
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END,
		CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100))
	HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;

	DROP TABLE #ActivePolicies;
END
')
END
Else
begin
exec('
ALTER PROCEDURE [dbo].[Dashboard_SalesChart_Get]
	@RangeStart date,
	@RangeEnd date,
	@Granularity nvarchar(5)
AS
BEGIN
	SET NOCOUNT ON;

	-- Gross premium by insurance type and by company for one dashboard chart period.
	-- Anything other than Day is treated as Month. No dynamic SQL.
	-- No AgencyId parameter. This procedure reads only the current tenant database.
	DECLARE @UseDay bit = CASE WHEN @Granularity = N''Day'' THEN 1 ELSE 0 END;

	IF OBJECT_ID(N''tempdb..#ActivePolicies'') IS NOT NULL
		DROP TABLE #ActivePolicies;

	SELECT
		CAST(pd.PolicyStartDate AS date) AS PolicyStartDate,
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
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END AS BucketStart,
		CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150)) AS SeriesName,
		CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium
	FROM #ActivePolicies AS ap
	INNER JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = ap.InsuranceTypeID
	WHERE ap.PolicyStartDate >= @RangeStart
		AND ap.PolicyStartDate < @RangeEnd
		AND NULLIF(LTRIM(RTRIM(it.InsuranceType)), N'''') IS NOT NULL
	GROUP BY
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END,
		CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150))
	HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;

	SELECT
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END AS BucketStart,
		CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100)) AS SeriesName,
		CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium
	FROM #ActivePolicies AS ap
	INNER JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = ap.Company
	WHERE ap.PolicyStartDate >= @RangeStart
		AND ap.PolicyStartDate < @RangeEnd
		AND NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''') IS NOT NULL
	GROUP BY
		CASE
			WHEN @UseDay = 1 THEN ap.PolicyStartDate
			ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)
		END,
		CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100))
	HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;

	DROP TABLE #ActivePolicies;
END
')
end
GO

if object_ID('[dbo].[Dashboard_LeadFollowUps_GetAll]') is null
begin
exec('
CREATE PROCEDURE [dbo].[Dashboard_LeadFollowUps_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''NextFollowUpDate ASC'',
	@AsOfDate date
AS
BEGIN
	SET NOCOUNT ON;

	-- Leads whose next follow-up falls on the Kolkata as-of date.
	-- Converted and deleted leads are excluded. IsActive is not filtered, matching Lead_GetAll.
	-- The lead list is agency-wide, so this grid is not filtered by AssignedTo or CreatedByUserId.
	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;
	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortName nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;
	DECLARE @OrderBy nvarchar(80) = CASE @SortName
		WHEN N''FIRSTNAME'' THEN N''FirstName''
		WHEN N''LASTNAME'' THEN N''LastName''
		WHEN N''PHONENUMBER'' THEN N''PhoneNumber''
		WHEN N''EMAIL'' THEN N''Email''
		WHEN N''POLICYTYPE'' THEN N''PolicyType''
		WHEN N''LEADSOURCE'' THEN N''LeadSource''
		WHEN N''LEADSTATUS'' THEN N''LeadStatus''
		WHEN N''INQUIRYDATE'' THEN N''InquiryDate''
		WHEN N''NEXTFOLLOWUPDATE'' THEN N''NextFollowUpDate''
		ELSE N''''
	END;
	IF @OrderBy = N''''
		SET @OrderBy = N''NextFollowUpDate ASC, FirstName ASC'';
	ELSE
		SET @OrderBy = @OrderBy + N'' '' + @SortDir;
	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100), @AsOfDate date'';

	SELECT COUNT(*) AS TotalRecords
	FROM dbo.LeadManagement AS lead
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = lead.PolicyTypeID
	LEFT JOIN dbo.LeadStatus AS ls ON ls.LeadStatusID = lead.LeadStatus
	WHERE lead.NextFollowUpDate IS NOT NULL
		AND lead.NextFollowUpDate >= @AsOfDate
		AND lead.NextFollowUpDate < DATEADD(day, 1, @AsOfDate)
		AND ISNULL(lead.IsDeleted, 0) <> 1
		AND lead.ConvertedCustomerID IS NULL
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR lead.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR lead.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR lead.PhoneNumber LIKE N''%'' + @SearchTerm + N''%''
			OR lead.Email LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		lead.FirstName,
		lead.LastName,
		lead.PhoneNumber,
		lead.Email,
		it.InsuranceType AS PolicyType,
		lead.LeadSource,
		ls.LeadStatus,
		lead.InquiryDate,
		lead.NextFollowUpDate,
		lead.Notes
	FROM dbo.LeadManagement AS lead
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = lead.PolicyTypeID
	LEFT JOIN dbo.LeadStatus AS ls ON ls.LeadStatusID = lead.LeadStatus
	WHERE lead.NextFollowUpDate IS NOT NULL
		AND lead.NextFollowUpDate >= @AsOfDate
		AND lead.NextFollowUpDate < DATEADD(day, 1, @AsOfDate)
		AND ISNULL(lead.IsDeleted, 0) <> 1
		AND lead.ConvertedCustomerID IS NULL
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR lead.FirstName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR lead.LastName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR lead.PhoneNumber LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR lead.Email LIKE N''''%'''' + @SearchTerm + N''''%''''
		)
	ORDER BY '' + @OrderBy + N''
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY'';

	EXEC sp_executesql
		@sql,
		@params,
		@PageNumber = @PageNumber,
		@PageSize = @PageSize,
		@SearchTerm = @SearchTerm,
		@AsOfDate = @AsOfDate;
END
')
END
Else
begin
exec('
ALTER PROCEDURE [dbo].[Dashboard_LeadFollowUps_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''NextFollowUpDate ASC'',
	@AsOfDate date
AS
BEGIN
	SET NOCOUNT ON;

	-- Leads whose next follow-up falls on the Kolkata as-of date.
	-- Converted and deleted leads are excluded. IsActive is not filtered, matching Lead_GetAll.
	-- The lead list is agency-wide, so this grid is not filtered by AssignedTo or CreatedByUserId.
	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;
	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortName nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;
	DECLARE @OrderBy nvarchar(80) = CASE @SortName
		WHEN N''FIRSTNAME'' THEN N''FirstName''
		WHEN N''LASTNAME'' THEN N''LastName''
		WHEN N''PHONENUMBER'' THEN N''PhoneNumber''
		WHEN N''EMAIL'' THEN N''Email''
		WHEN N''POLICYTYPE'' THEN N''PolicyType''
		WHEN N''LEADSOURCE'' THEN N''LeadSource''
		WHEN N''LEADSTATUS'' THEN N''LeadStatus''
		WHEN N''INQUIRYDATE'' THEN N''InquiryDate''
		WHEN N''NEXTFOLLOWUPDATE'' THEN N''NextFollowUpDate''
		ELSE N''''
	END;
	IF @OrderBy = N''''
		SET @OrderBy = N''NextFollowUpDate ASC, FirstName ASC'';
	ELSE
		SET @OrderBy = @OrderBy + N'' '' + @SortDir;
	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100), @AsOfDate date'';

	SELECT COUNT(*) AS TotalRecords
	FROM dbo.LeadManagement AS lead
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = lead.PolicyTypeID
	LEFT JOIN dbo.LeadStatus AS ls ON ls.LeadStatusID = lead.LeadStatus
	WHERE lead.NextFollowUpDate IS NOT NULL
		AND lead.NextFollowUpDate >= @AsOfDate
		AND lead.NextFollowUpDate < DATEADD(day, 1, @AsOfDate)
		AND ISNULL(lead.IsDeleted, 0) <> 1
		AND lead.ConvertedCustomerID IS NULL
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR lead.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR lead.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR lead.PhoneNumber LIKE N''%'' + @SearchTerm + N''%''
			OR lead.Email LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		lead.FirstName,
		lead.LastName,
		lead.PhoneNumber,
		lead.Email,
		it.InsuranceType AS PolicyType,
		lead.LeadSource,
		ls.LeadStatus,
		lead.InquiryDate,
		lead.NextFollowUpDate,
		lead.Notes
	FROM dbo.LeadManagement AS lead
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = lead.PolicyTypeID
	LEFT JOIN dbo.LeadStatus AS ls ON ls.LeadStatusID = lead.LeadStatus
	WHERE lead.NextFollowUpDate IS NOT NULL
		AND lead.NextFollowUpDate >= @AsOfDate
		AND lead.NextFollowUpDate < DATEADD(day, 1, @AsOfDate)
		AND ISNULL(lead.IsDeleted, 0) <> 1
		AND lead.ConvertedCustomerID IS NULL
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR lead.FirstName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR lead.LastName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR lead.PhoneNumber LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR lead.Email LIKE N''''%'''' + @SearchTerm + N''''%''''
		)
	ORDER BY '' + @OrderBy + N''
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY'';

	EXEC sp_executesql
		@sql,
		@params,
		@PageNumber = @PageNumber,
		@PageSize = @PageSize,
		@SearchTerm = @SearchTerm,
		@AsOfDate = @AsOfDate;
END
')
end
GO
