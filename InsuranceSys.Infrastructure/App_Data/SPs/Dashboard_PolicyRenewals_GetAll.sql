if object_ID('[dbo].[Dashboard_PolicyRenewals_GetAll]') is null
begin
exec('
CREATE PROCEDURE [dbo].[Dashboard_PolicyRenewals_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''FirstName ASC'',
	@AsOfDate date,
	@WindowDays int
AS
BEGIN
	SET NOCOUNT ON;

	-- Policies due in the signed-in agency window for the dashboard policy grid.
	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100), @AsOfDate date, @WindowDays int'';

	SELECT COUNT(*) AS TotalRecords

	FROM dbo.PolicyDetails AS pd
	INNER JOIN dbo.CustomersInfo AS c ON c.CustomerID = pd.CustomerID
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = pd.InsuranceTypeID
	LEFT JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = pd.Company
	CROSS APPLY (
		SELECT CASE
			WHEN pd.Company IS NULL OR pd.Company <= 0 THEN NULL
			WHEN NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''') IS NOT NULL THEN cm.CompanyName
			ELSE CONVERT(varchar(20), pd.Company)
		END AS InsurerName
	) AS insurer
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND ISNULL(pd.IsActive, 0) = 1
		AND ISNULL(pd.IsDeleted, 0) = 0
		AND pd.PolicyDueDate IS NOT NULL
		AND CAST(pd.PolicyDueDate AS date) >= @AsOfDate
		AND CAST(pd.PolicyDueDate AS date) <= DATEADD(day, @WindowDays, @AsOfDate)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR c.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR pd.PolicyNumber LIKE N''%'' + @SearchTerm + N''%''
			OR it.InsuranceType LIKE N''%'' + @SearchTerm + N''%''
			OR insurer.InsurerName LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		c.FirstName,
		c.LastName,
		it.InsuranceType AS PolicyType,
		insurer.InsurerName,
		pd.PolicyNumber,
		CAST(pd.PolicyDueDate AS date) AS PremiumDate,
		pd.GrosssPremium AS Premium,
		c.EncryptedCustomerId,
		pd.PolicyID AS PolicyId

	FROM dbo.PolicyDetails AS pd
	INNER JOIN dbo.CustomersInfo AS c ON c.CustomerID = pd.CustomerID
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = pd.InsuranceTypeID
	LEFT JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = pd.Company
	CROSS APPLY (
		SELECT CASE
			WHEN pd.Company IS NULL OR pd.Company <= 0 THEN NULL
			WHEN NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''''''') IS NOT NULL THEN cm.CompanyName
			ELSE CONVERT(varchar(20), pd.Company)
		END AS InsurerName
	) AS insurer
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND ISNULL(pd.IsActive, 0) = 1
		AND ISNULL(pd.IsDeleted, 0) = 0
		AND pd.PolicyDueDate IS NOT NULL
		AND CAST(pd.PolicyDueDate AS date) >= @AsOfDate
		AND CAST(pd.PolicyDueDate AS date) <= DATEADD(day, @WindowDays, @AsOfDate)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR c.LastName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR pd.PolicyNumber LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR it.InsuranceType LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR insurer.InsurerName LIKE N''''%'''' + @SearchTerm + N''''%''''
		)
	ORDER BY '' + @SortExp + N''
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY'';

	EXEC sp_executesql
		@sql,
		@params,
		@PageNumber = @PageNumber,
		@PageSize = @PageSize,
		@SearchTerm = @SearchTerm,
		@AsOfDate = @AsOfDate,
		@WindowDays = @WindowDays;
END
')
END
Else
begin
exec('
ALTER PROCEDURE [dbo].[Dashboard_PolicyRenewals_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''FirstName ASC'',
	@AsOfDate date,
	@WindowDays int
AS
BEGIN
	SET NOCOUNT ON;

	-- Policies due in the signed-in agency window for the dashboard policy grid.
	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100), @AsOfDate date, @WindowDays int'';

	SELECT COUNT(*) AS TotalRecords

	FROM dbo.PolicyDetails AS pd
	INNER JOIN dbo.CustomersInfo AS c ON c.CustomerID = pd.CustomerID
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = pd.InsuranceTypeID
	LEFT JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = pd.Company
	CROSS APPLY (
		SELECT CASE
			WHEN pd.Company IS NULL OR pd.Company <= 0 THEN NULL
			WHEN NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''') IS NOT NULL THEN cm.CompanyName
			ELSE CONVERT(varchar(20), pd.Company)
		END AS InsurerName
	) AS insurer
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND ISNULL(pd.IsActive, 0) = 1
		AND ISNULL(pd.IsDeleted, 0) = 0
		AND pd.PolicyDueDate IS NOT NULL
		AND CAST(pd.PolicyDueDate AS date) >= @AsOfDate
		AND CAST(pd.PolicyDueDate AS date) <= DATEADD(day, @WindowDays, @AsOfDate)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR c.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR pd.PolicyNumber LIKE N''%'' + @SearchTerm + N''%''
			OR it.InsuranceType LIKE N''%'' + @SearchTerm + N''%''
			OR insurer.InsurerName LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		c.FirstName,
		c.LastName,
		it.InsuranceType AS PolicyType,
		insurer.InsurerName,
		pd.PolicyNumber,
		CAST(pd.PolicyDueDate AS date) AS PremiumDate,
		pd.GrosssPremium AS Premium,
		c.EncryptedCustomerId,
		pd.PolicyID AS PolicyId

	FROM dbo.PolicyDetails AS pd
	INNER JOIN dbo.CustomersInfo AS c ON c.CustomerID = pd.CustomerID
	LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = pd.InsuranceTypeID
	LEFT JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = pd.Company
	CROSS APPLY (
		SELECT CASE
			WHEN pd.Company IS NULL OR pd.Company <= 0 THEN NULL
			WHEN NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''''''') IS NOT NULL THEN cm.CompanyName
			ELSE CONVERT(varchar(20), pd.Company)
		END AS InsurerName
	) AS insurer
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND ISNULL(pd.IsActive, 0) = 1
		AND ISNULL(pd.IsDeleted, 0) = 0
		AND pd.PolicyDueDate IS NOT NULL
		AND CAST(pd.PolicyDueDate AS date) >= @AsOfDate
		AND CAST(pd.PolicyDueDate AS date) <= DATEADD(day, @WindowDays, @AsOfDate)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR c.LastName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR pd.PolicyNumber LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR it.InsuranceType LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR insurer.InsurerName LIKE N''''%'''' + @SearchTerm + N''''%''''
		)
	ORDER BY '' + @SortExp + N''
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY'';

	EXEC sp_executesql
		@sql,
		@params,
		@PageNumber = @PageNumber,
		@PageSize = @PageSize,
		@SearchTerm = @SearchTerm,
		@AsOfDate = @AsOfDate,
		@WindowDays = @WindowDays;
END
')
end
