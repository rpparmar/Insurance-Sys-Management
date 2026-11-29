if object_ID('[dbo].[Dashboard_Anniversaries_GetAll]') is null
begin
exec('
CREATE PROCEDURE [dbo].[Dashboard_Anniversaries_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''FirstName ASC'',
	@AsOfDate date,
	@WindowDays int
AS
BEGIN
	SET NOCOUNT ON;

	-- Anniversaries inside the occasion window for the dashboard anniversary grid.
	DECLARE @Year int = YEAR(@AsOfDate);
	DECLARE @NextYear int = @Year + 1;
	DECLARE @ThisLeap bit = CASE WHEN (@Year % 4 = 0 AND (@Year % 100 <> 0 OR @Year % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @NextLeap bit = CASE WHEN (@NextYear % 4 = 0 AND (@NextYear % 100 <> 0 OR @NextYear % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @WindowEnd date = DATEADD(day, @WindowDays, @AsOfDate);
	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortColumn nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(@SortToken, 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;

	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;

	IF @SortColumn NOT IN (N''FIRSTNAME'', N''LASTNAME'', N''PHONE'', N''EMAIL'', N''ANNIVERSARY'')
	BEGIN
		SET @SortColumn = N''FIRSTNAME'';
		SET @SortDir = N''ASC'';
	END

	IF OBJECT_ID(N''tempdb..#Anniversaries'') IS NOT NULL
		DROP TABLE #Anniversaries;

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		picked.UpcomingDate AS Anniversary,
		c.EncryptedCustomerId
	INTO #Anniversaries
	FROM dbo.CustomersInfo AS c
	CROSS APPLY (
		SELECT
			MONTH(c.AnniversaryDate) AS SrcMonth,
			CASE WHEN MONTH(c.AnniversaryDate) = 2 AND DAY(c.AnniversaryDate) = 29 AND @ThisLeap = 0 THEN 28 ELSE DAY(c.AnniversaryDate) END AS ThisDay,
			CASE WHEN MONTH(c.AnniversaryDate) = 2 AND DAY(c.AnniversaryDate) = 29 AND @NextLeap = 0 THEN 28 ELSE DAY(c.AnniversaryDate) END AS NextDay
	) AS parts
	CROSS APPLY (
		SELECT
			DATEFROMPARTS(@Year, parts.SrcMonth, parts.ThisDay) AS ThisOccurrence,
			DATEFROMPARTS(@NextYear, parts.SrcMonth, parts.NextDay) AS NextOccurrence
	) AS occ
	CROSS APPLY (
		SELECT CASE
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= @WindowEnd THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= @WindowEnd THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.AnniversaryDate IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR c.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR c.Phone LIKE N''%'' + @SearchTerm + N''%''
			OR c.Email LIKE N''%'' + @SearchTerm + N''%''
		);

	SELECT COUNT(*) AS TotalRecords
	FROM #Anniversaries;

	SELECT
		FirstName,
		LastName,
		Phone,
		Email,
		Anniversary,
		EncryptedCustomerId
	FROM #Anniversaries
	ORDER BY
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''ASC'' THEN FirstName END ASC,
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''DESC'' THEN FirstName END DESC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''ASC'' THEN LastName END ASC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''DESC'' THEN LastName END DESC,
		CASE WHEN @SortColumn = N''PHONE'' AND @SortDir = N''ASC'' THEN Phone END ASC,
		CASE WHEN @SortColumn = N''PHONE'' AND @SortDir = N''DESC'' THEN Phone END DESC,
		CASE WHEN @SortColumn = N''EMAIL'' AND @SortDir = N''ASC'' THEN Email END ASC,
		CASE WHEN @SortColumn = N''EMAIL'' AND @SortDir = N''DESC'' THEN Email END DESC,
		CASE WHEN @SortColumn = N''ANNIVERSARY'' AND @SortDir = N''ASC'' THEN Anniversary END ASC,
		CASE WHEN @SortColumn = N''ANNIVERSARY'' AND @SortDir = N''DESC'' THEN Anniversary END DESC,
		FirstName ASC,
		EncryptedCustomerId ASC
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY;

	DROP TABLE #Anniversaries;
END
')
END
Else
begin
exec('
ALTER PROCEDURE [dbo].[Dashboard_Anniversaries_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''FirstName ASC'',
	@AsOfDate date,
	@WindowDays int
AS
BEGIN
	SET NOCOUNT ON;

	-- Anniversaries inside the occasion window for the dashboard anniversary grid.
	DECLARE @Year int = YEAR(@AsOfDate);
	DECLARE @NextYear int = @Year + 1;
	DECLARE @ThisLeap bit = CASE WHEN (@Year % 4 = 0 AND (@Year % 100 <> 0 OR @Year % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @NextLeap bit = CASE WHEN (@NextYear % 4 = 0 AND (@NextYear % 100 <> 0 OR @NextYear % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @WindowEnd date = DATEADD(day, @WindowDays, @AsOfDate);
	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortColumn nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(@SortToken, 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;

	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;

	IF @SortColumn NOT IN (N''FIRSTNAME'', N''LASTNAME'', N''PHONE'', N''EMAIL'', N''ANNIVERSARY'')
	BEGIN
		SET @SortColumn = N''FIRSTNAME'';
		SET @SortDir = N''ASC'';
	END

	IF OBJECT_ID(N''tempdb..#Anniversaries'') IS NOT NULL
		DROP TABLE #Anniversaries;

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		picked.UpcomingDate AS Anniversary,
		c.EncryptedCustomerId
	INTO #Anniversaries
	FROM dbo.CustomersInfo AS c
	CROSS APPLY (
		SELECT
			MONTH(c.AnniversaryDate) AS SrcMonth,
			CASE WHEN MONTH(c.AnniversaryDate) = 2 AND DAY(c.AnniversaryDate) = 29 AND @ThisLeap = 0 THEN 28 ELSE DAY(c.AnniversaryDate) END AS ThisDay,
			CASE WHEN MONTH(c.AnniversaryDate) = 2 AND DAY(c.AnniversaryDate) = 29 AND @NextLeap = 0 THEN 28 ELSE DAY(c.AnniversaryDate) END AS NextDay
	) AS parts
	CROSS APPLY (
		SELECT
			DATEFROMPARTS(@Year, parts.SrcMonth, parts.ThisDay) AS ThisOccurrence,
			DATEFROMPARTS(@NextYear, parts.SrcMonth, parts.NextDay) AS NextOccurrence
	) AS occ
	CROSS APPLY (
		SELECT CASE
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= @WindowEnd THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= @WindowEnd THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.AnniversaryDate IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR c.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR c.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR c.Phone LIKE N''%'' + @SearchTerm + N''%''
			OR c.Email LIKE N''%'' + @SearchTerm + N''%''
		);

	SELECT COUNT(*) AS TotalRecords
	FROM #Anniversaries;

	SELECT
		FirstName,
		LastName,
		Phone,
		Email,
		Anniversary,
		EncryptedCustomerId
	FROM #Anniversaries
	ORDER BY
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''ASC'' THEN FirstName END ASC,
		CASE WHEN @SortColumn = N''FIRSTNAME'' AND @SortDir = N''DESC'' THEN FirstName END DESC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''ASC'' THEN LastName END ASC,
		CASE WHEN @SortColumn = N''LASTNAME'' AND @SortDir = N''DESC'' THEN LastName END DESC,
		CASE WHEN @SortColumn = N''PHONE'' AND @SortDir = N''ASC'' THEN Phone END ASC,
		CASE WHEN @SortColumn = N''PHONE'' AND @SortDir = N''DESC'' THEN Phone END DESC,
		CASE WHEN @SortColumn = N''EMAIL'' AND @SortDir = N''ASC'' THEN Email END ASC,
		CASE WHEN @SortColumn = N''EMAIL'' AND @SortDir = N''DESC'' THEN Email END DESC,
		CASE WHEN @SortColumn = N''ANNIVERSARY'' AND @SortDir = N''ASC'' THEN Anniversary END ASC,
		CASE WHEN @SortColumn = N''ANNIVERSARY'' AND @SortDir = N''DESC'' THEN Anniversary END DESC,
		FirstName ASC,
		EncryptedCustomerId ASC
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY;

	DROP TABLE #Anniversaries;
END
')
end
