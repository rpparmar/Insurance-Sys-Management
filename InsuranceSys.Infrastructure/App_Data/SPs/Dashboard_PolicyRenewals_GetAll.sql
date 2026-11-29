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
	DECLARE @WindowEnd date = DATEADD(day, @WindowDays, @AsOfDate);
	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortColumn nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(@SortToken, 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;

	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;

	IF @SortColumn NOT IN (N''FIRSTNAME'', N''LASTNAME'', N''POLICYTYPE'', N''INSURERNAME'', N''POLICYNUMBER'', N''PREMIUMDATE'', N''PREMIUM'')
	BEGIN
		SET @SortColumn = N''FIRSTNAME'';
		SET @SortDir = N''ASC'';
	END

	IF OBJECT_ID(N''tempdb..#PolicyRenewals'') IS NOT NULL
		DROP TABLE #PolicyRenewals;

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
	INTO #PolicyRenewals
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
		AND CAST(pd.PolicyDueDate AS date) <= @WindowEnd
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR c.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR pd.PolicyNumber LIKE N''%'' + @SearchTerm + N''%''
			OR it.InsuranceType LIKE N''%'' + @SearchTerm + N''%''
			OR insurer.InsurerName LIKE N''%'' + @SearchTerm + N''%''
		);

	SELECT COUNT(*) AS TotalRecords
	FROM #PolicyRenewals;

	SELECT
		FirstName,
		LastName,
		PolicyType,
		InsurerName,
		PolicyNumber,
		PremiumDate,
		Premium,
		EncryptedCustomerId,
		PolicyId
	FROM #PolicyRenewals
	ORDER BY
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''ASC'' THEN FirstName END ASC,
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''DESC'' THEN FirstName END DESC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''ASC'' THEN LastName END ASC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''DESC'' THEN LastName END DESC,
		CASE WHEN @SortColumn = N''POLICYTYPE'' AND @SortDir = N''ASC'' THEN PolicyType END ASC,
		CASE WHEN @SortColumn = N''POLICYTYPE'' AND @SortDir = N''DESC'' THEN PolicyType END DESC,
		CASE WHEN @SortColumn = N''INSURERNAME'' AND @SortDir = N''ASC'' THEN InsurerName END ASC,
		CASE WHEN @SortColumn = N''INSURERNAME'' AND @SortDir = N''DESC'' THEN InsurerName END DESC,
		CASE WHEN @SortColumn = N''POLICYNUMBER'' AND @SortDir = N''ASC'' THEN PolicyNumber END ASC,
		CASE WHEN @SortColumn = N''POLICYNUMBER'' AND @SortDir = N''DESC'' THEN PolicyNumber END DESC,
		CASE WHEN @SortColumn = N''PREMIUMDATE'' AND @SortDir = N''ASC'' THEN PremiumDate END ASC,
		CASE WHEN @SortColumn = N''PREMIUMDATE'' AND @SortDir = N''DESC'' THEN PremiumDate END DESC,
		CASE WHEN @SortColumn = N''PREMIUM'' AND @SortDir = N''ASC'' THEN Premium END ASC,
		CASE WHEN @SortColumn = N''PREMIUM'' AND @SortDir = N''DESC'' THEN Premium END DESC,
		FirstName ASC,
		PolicyId ASC
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY;

	DROP TABLE #PolicyRenewals;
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
	DECLARE @WindowEnd date = DATEADD(day, @WindowDays, @AsOfDate);
	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortColumn nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(@SortToken, 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;

	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;

	IF @SortColumn NOT IN (N''FIRSTNAME'', N''LASTNAME'', N''POLICYTYPE'', N''INSURERNAME'', N''POLICYNUMBER'', N''PREMIUMDATE'', N''PREMIUM'')
	BEGIN
		SET @SortColumn = N''FIRSTNAME'';
		SET @SortDir = N''ASC'';
	END

	IF OBJECT_ID(N''tempdb..#PolicyRenewals'') IS NOT NULL
		DROP TABLE #PolicyRenewals;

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
	INTO #PolicyRenewals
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
		AND CAST(pd.PolicyDueDate AS date) <= @WindowEnd
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR c.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR pd.PolicyNumber LIKE N''%'' + @SearchTerm + N''%''
			OR it.InsuranceType LIKE N''%'' + @SearchTerm + N''%''
			OR insurer.InsurerName LIKE N''%'' + @SearchTerm + N''%''
		);

	SELECT COUNT(*) AS TotalRecords
	FROM #PolicyRenewals;

	SELECT
		FirstName,
		LastName,
		PolicyType,
		InsurerName,
		PolicyNumber,
		PremiumDate,
		Premium,
		EncryptedCustomerId,
		PolicyId
	FROM #PolicyRenewals
	ORDER BY
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''ASC'' THEN FirstName END ASC,
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''DESC'' THEN FirstName END DESC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''ASC'' THEN LastName END ASC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''DESC'' THEN LastName END DESC,
		CASE WHEN @SortColumn = N''POLICYTYPE'' AND @SortDir = N''ASC'' THEN PolicyType END ASC,
		CASE WHEN @SortColumn = N''POLICYTYPE'' AND @SortDir = N''DESC'' THEN PolicyType END DESC,
		CASE WHEN @SortColumn = N''INSURERNAME'' AND @SortDir = N''ASC'' THEN InsurerName END ASC,
		CASE WHEN @SortColumn = N''INSURERNAME'' AND @SortDir = N''DESC'' THEN InsurerName END DESC,
		CASE WHEN @SortColumn = N''POLICYNUMBER'' AND @SortDir = N''ASC'' THEN PolicyNumber END ASC,
		CASE WHEN @SortColumn = N''POLICYNUMBER'' AND @SortDir = N''DESC'' THEN PolicyNumber END DESC,
		CASE WHEN @SortColumn = N''PREMIUMDATE'' AND @SortDir = N''ASC'' THEN PremiumDate END ASC,
		CASE WHEN @SortColumn = N''PREMIUMDATE'' AND @SortDir = N''DESC'' THEN PremiumDate END DESC,
		CASE WHEN @SortColumn = N''PREMIUM'' AND @SortDir = N''ASC'' THEN Premium END ASC,
		CASE WHEN @SortColumn = N''PREMIUM'' AND @SortDir = N''DESC'' THEN Premium END DESC,
		FirstName ASC,
		PolicyId ASC
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY;

	DROP TABLE #PolicyRenewals;
END
')
end
