if object_ID('[dbo].[Dashboard_Occasions_GetAll]') is null
begin
exec('
CREATE PROCEDURE [dbo].[Dashboard_Occasions_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''FirstName ASC'',
	@AsOfDate date,
	@WindowDays int,
	@OccasionFilter nvarchar(20) = N''All''
AS
BEGIN
	SET NOCOUNT ON;

	-- Birthdays and anniversaries inside the next 7 days for the dashboard occasions grid.
	-- 29 February is observed on 28 February when that year is not a leap year.
	-- A window that crosses 1 January uses the next year''s occurrence.
	DECLARE @Year int = YEAR(@AsOfDate);
	DECLARE @NextYear int = @Year + 1;
	DECLARE @ThisLeap bit = CASE WHEN (@Year % 4 = 0 AND (@Year % 100 <> 0 OR @Year % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @NextLeap bit = CASE WHEN (@NextYear % 4 = 0 AND (@NextYear % 100 <> 0 OR @NextYear % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100), @AsOfDate date, @WindowDays int, @OccasionFilter nvarchar(20), @Year int, @NextYear int, @ThisLeap bit, @NextLeap bit'';

	SELECT COUNT(*) AS TotalRecords

	FROM (

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''Birthday'' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
	FROM dbo.CustomersInfo AS c
	CROSS APPLY (
		SELECT
			MONTH(c.DOB) AS SrcMonth,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @ThisLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS ThisDay,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @NextLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS NextDay
	) AS parts
	CROSS APPLY (
		SELECT
			DATEFROMPARTS(@Year, parts.SrcMonth, parts.ThisDay) AS ThisOccurrence,
			DATEFROMPARTS(@NextYear, parts.SrcMonth, parts.NextDay) AS NextOccurrence
	) AS occ
	CROSS APPLY (
		SELECT CASE
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.DOB IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
		UNION ALL

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''Anniversary'' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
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
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.AnniversaryDate IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
	) AS occasions
	WHERE (
			@OccasionFilter IS NULL
			OR @OccasionFilter NOT IN (N''Birthday'', N''Anniversary'')
			OR occasions.Occasion = @OccasionFilter
		)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR occasions.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.Phone LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.Email LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.Occasion LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		occasions.FirstName,
		occasions.LastName,
		occasions.Phone,
		occasions.Email,
		occasions.Occasion,
		occasions.OccasionDate,
		occasions.EncryptedCustomerId

	FROM (

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''''Birthday'''' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
	FROM dbo.CustomersInfo AS c
	CROSS APPLY (
		SELECT
			MONTH(c.DOB) AS SrcMonth,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @ThisLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS ThisDay,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @NextLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS NextDay
	) AS parts
	CROSS APPLY (
		SELECT
			DATEFROMPARTS(@Year, parts.SrcMonth, parts.ThisDay) AS ThisOccurrence,
			DATEFROMPARTS(@NextYear, parts.SrcMonth, parts.NextDay) AS NextOccurrence
	) AS occ
	CROSS APPLY (
		SELECT CASE
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.DOB IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
		UNION ALL

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''''Anniversary'''' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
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
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.AnniversaryDate IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
	) AS occasions
	WHERE (
			@OccasionFilter IS NULL
			OR @OccasionFilter NOT IN (N''''Birthday'''', N''''Anniversary'''')
			OR occasions.Occasion = @OccasionFilter
		)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR occasions.FirstName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.LastName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.Phone LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.Email LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.Occasion LIKE N''''%'''' + @SearchTerm + N''''%''''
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
		@WindowDays = @WindowDays,
		@OccasionFilter = @OccasionFilter,
		@Year = @Year,
		@NextYear = @NextYear,
		@ThisLeap = @ThisLeap,
		@NextLeap = @NextLeap;
END
')
END
Else
begin
exec('
ALTER PROCEDURE [dbo].[Dashboard_Occasions_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''FirstName ASC'',
	@AsOfDate date,
	@WindowDays int,
	@OccasionFilter nvarchar(20) = N''All''
AS
BEGIN
	SET NOCOUNT ON;

	-- Birthdays and anniversaries inside the next 7 days for the dashboard occasions grid.
	-- 29 February is observed on 28 February when that year is not a leap year.
	-- A window that crosses 1 January uses the next year''s occurrence.
	DECLARE @Year int = YEAR(@AsOfDate);
	DECLARE @NextYear int = @Year + 1;
	DECLARE @ThisLeap bit = CASE WHEN (@Year % 4 = 0 AND (@Year % 100 <> 0 OR @Year % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @NextLeap bit = CASE WHEN (@NextYear % 4 = 0 AND (@NextYear % 100 <> 0 OR @NextYear % 400 = 0)) THEN 1 ELSE 0 END;
	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100), @AsOfDate date, @WindowDays int, @OccasionFilter nvarchar(20), @Year int, @NextYear int, @ThisLeap bit, @NextLeap bit'';

	SELECT COUNT(*) AS TotalRecords

	FROM (

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''Birthday'' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
	FROM dbo.CustomersInfo AS c
	CROSS APPLY (
		SELECT
			MONTH(c.DOB) AS SrcMonth,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @ThisLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS ThisDay,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @NextLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS NextDay
	) AS parts
	CROSS APPLY (
		SELECT
			DATEFROMPARTS(@Year, parts.SrcMonth, parts.ThisDay) AS ThisOccurrence,
			DATEFROMPARTS(@NextYear, parts.SrcMonth, parts.NextDay) AS NextOccurrence
	) AS occ
	CROSS APPLY (
		SELECT CASE
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.DOB IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
		UNION ALL

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''Anniversary'' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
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
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.AnniversaryDate IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
	) AS occasions
	WHERE (
			@OccasionFilter IS NULL
			OR @OccasionFilter NOT IN (N''Birthday'', N''Anniversary'')
			OR occasions.Occasion = @OccasionFilter
		)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR occasions.FirstName LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.LastName LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.Phone LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.Email LIKE N''%'' + @SearchTerm + N''%''
			OR occasions.Occasion LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		occasions.FirstName,
		occasions.LastName,
		occasions.Phone,
		occasions.Email,
		occasions.Occasion,
		occasions.OccasionDate,
		occasions.EncryptedCustomerId

	FROM (

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''''Birthday'''' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
	FROM dbo.CustomersInfo AS c
	CROSS APPLY (
		SELECT
			MONTH(c.DOB) AS SrcMonth,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @ThisLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS ThisDay,
			CASE WHEN MONTH(c.DOB) = 2 AND DAY(c.DOB) = 29 AND @NextLeap = 0 THEN 28 ELSE DAY(c.DOB) END AS NextDay
	) AS parts
	CROSS APPLY (
		SELECT
			DATEFROMPARTS(@Year, parts.SrcMonth, parts.ThisDay) AS ThisOccurrence,
			DATEFROMPARTS(@NextYear, parts.SrcMonth, parts.NextDay) AS NextOccurrence
	) AS occ
	CROSS APPLY (
		SELECT CASE
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.DOB IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
		UNION ALL

	SELECT
		c.FirstName,
		c.LastName,
		c.Phone,
		c.Email,
		N''''Anniversary'''' AS Occasion,
		picked.UpcomingDate AS OccasionDate,
		c.EncryptedCustomerId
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
			WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.ThisOccurrence
			WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= DATEADD(day, @WindowDays, @AsOfDate) THEN occ.NextOccurrence
			ELSE NULL
		END AS UpcomingDate
	) AS picked
	WHERE ISNULL(c.IsActive, 0) = 1
		AND ISNULL(c.IsDeleted, 0) = 0
		AND c.AnniversaryDate IS NOT NULL
		AND picked.UpcomingDate IS NOT NULL
	) AS occasions
	WHERE (
			@OccasionFilter IS NULL
			OR @OccasionFilter NOT IN (N''''Birthday'''', N''''Anniversary'''')
			OR occasions.Occasion = @OccasionFilter
		)
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR occasions.FirstName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.LastName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.Phone LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.Email LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR occasions.Occasion LIKE N''''%'''' + @SearchTerm + N''''%''''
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
		@WindowDays = @WindowDays,
		@OccasionFilter = @OccasionFilter,
		@Year = @Year,
		@NextYear = @NextYear,
		@ThisLeap = @ThisLeap,
		@NextLeap = @NextLeap;
END
')
end

IF OBJECT_ID(N'[dbo].[Dashboard_Anniversaries_GetAll]', N'P') IS NOT NULL
	DROP PROCEDURE [dbo].[Dashboard_Anniversaries_GetAll];
IF OBJECT_ID(N'[dbo].[Dashboard_Birthdays_GetAll]', N'P') IS NOT NULL
	DROP PROCEDURE [dbo].[Dashboard_Birthdays_GetAll];
