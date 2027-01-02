-- Phase 14: Permission-aware, parameterized Dashboard_Occasions_GetAll stored procedure.
-- Safe to re-run on existing tenant databases after 019_DashboardOccasions_GetAll.sql.
-- Defaults @IncludeContactDetails to 0 (fail-safe).
-- Do not modify 019_DashboardOccasions_GetAll.sql or InsureSysManagement_Default.bak.

IF OBJECT_ID(N'[dbo].[Dashboard_Occasions_GetAll]', N'P') IS NULL
BEGIN
    EXEC(N'CREATE PROCEDURE [dbo].[Dashboard_Occasions_GetAll] AS BEGIN SET NOCOUNT ON; END');
END
GO

ALTER PROCEDURE [dbo].[Dashboard_Occasions_GetAll]
    @PageNumber INT = 0,
    @PageSize INT = 10,
    @SearchTerm NVARCHAR(100) = N'',
    @SortExp NVARCHAR(50) = N'FirstName ASC',
    @AsOfDate DATE,
    @WindowDays INT,
    @OccasionFilter NVARCHAR(20) = N'',
    @IncludeContactDetails BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    -- Birthdays and anniversaries in the next @WindowDays days for the combined dashboard grid.
    -- 29 February is observed on 28 February when that year is not a leap year.
    -- A window that crosses 1 January uses the next year's occurrence.
    DECLARE @Year INT = YEAR(@AsOfDate);
    DECLARE @NextYear INT = @Year + 1;
    DECLARE @ThisLeap BIT = CASE WHEN (@Year % 4 = 0 AND (@Year % 100 <> 0 OR @Year % 400 = 0)) THEN 1 ELSE 0 END;
    DECLARE @NextLeap BIT = CASE WHEN (@NextYear % 4 = 0 AND (@NextYear % 100 <> 0 OR @NextYear % 400 = 0)) THEN 1 ELSE 0 END;
    DECLARE @WindowEnd DATE = DATEADD(DAY, @WindowDays, @AsOfDate);

    IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
    IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;
    IF @PageSize > 200 SET @PageSize = 200;

    SET @IncludeContactDetails = ISNULL(@IncludeContactDetails, 0);
    SET @SearchTerm = NULLIF(LTRIM(RTRIM(ISNULL(@SearchTerm, N''))), N'');
    SET @OccasionFilter = NULLIF(LTRIM(RTRIM(ISNULL(@OccasionFilter, N''))), N'');

    DECLARE @SortToken NVARCHAR(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''))));
    DECLARE @SortName NVARCHAR(50) = LEFT(@SortToken, CHARINDEX(N' ', @SortToken + N' ') - 1);
    DECLARE @SortDir NVARCHAR(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N'DESC' THEN N'DESC' ELSE N'ASC' END;

    IF @SortName NOT IN (N'FIRSTNAME', N'LASTNAME', N'PHONE', N'EMAIL', N'OCCASION', N'OCCASIONDATE')
        OR (@SortName IN (N'PHONE', N'EMAIL') AND @IncludeContactDetails <> 1)
    BEGIN
        SET @SortName = N'FIRSTNAME';
        SET @SortDir = N'ASC';
    END;

    IF OBJECT_ID(N'tempdb..#Occasions') IS NOT NULL
        DROP TABLE #Occasions;

    CREATE TABLE #Occasions
    (
        FirstName NVARCHAR(50) NOT NULL,
        LastName NVARCHAR(50) NULL,
        Phone NVARCHAR(20) NULL,
        Email NVARCHAR(100) NULL,
        Occasion NVARCHAR(20) NOT NULL,
        OccasionDate DATE NOT NULL,
        EncryptedCustomerId NVARCHAR(500) NULL
    );

    INSERT INTO #Occasions (FirstName, LastName, Phone, Email, Occasion, OccasionDate, EncryptedCustomerId)
    SELECT
        c.FirstName,
        c.LastName,
        CASE WHEN @IncludeContactDetails = 1 THEN c.Phone ELSE CAST(NULL AS NVARCHAR(20)) END,
        CASE WHEN @IncludeContactDetails = 1 THEN c.Email ELSE CAST(NULL AS NVARCHAR(100)) END,
        N'Birthday',
        picked.UpcomingDate,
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
            WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= @WindowEnd THEN occ.ThisOccurrence
            WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= @WindowEnd THEN occ.NextOccurrence
            ELSE NULL
        END AS UpcomingDate
    ) AS picked
    WHERE ISNULL(c.IsActive, 0) = 1
        AND ISNULL(c.IsDeleted, 0) = 0
        AND c.DOB IS NOT NULL
        AND picked.UpcomingDate IS NOT NULL
        AND (@OccasionFilter IS NULL OR @OccasionFilter = N'Birthday')
        AND (
            @SearchTerm IS NULL
            OR c.FirstName LIKE N'%' + @SearchTerm + N'%'
            OR c.LastName LIKE N'%' + @SearchTerm + N'%'
            OR (
                @IncludeContactDetails = 1
                AND (
                    c.Phone LIKE N'%' + @SearchTerm + N'%'
                    OR c.Email LIKE N'%' + @SearchTerm + N'%'
                )
            )
        )

    UNION ALL

    SELECT
        c.FirstName,
        c.LastName,
        CASE WHEN @IncludeContactDetails = 1 THEN c.Phone ELSE CAST(NULL AS NVARCHAR(20)) END,
        CASE WHEN @IncludeContactDetails = 1 THEN c.Email ELSE CAST(NULL AS NVARCHAR(100)) END,
        N'Anniversary',
        picked.UpcomingDate,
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
            WHEN occ.ThisOccurrence >= @AsOfDate AND occ.ThisOccurrence <= @WindowEnd THEN occ.ThisOccurrence
            WHEN occ.NextOccurrence >= @AsOfDate AND occ.NextOccurrence <= @WindowEnd THEN occ.NextOccurrence
            ELSE NULL
        END AS UpcomingDate
    ) AS picked
    WHERE ISNULL(c.IsActive, 0) = 1
        AND ISNULL(c.IsDeleted, 0) = 0
        AND c.AnniversaryDate IS NOT NULL
        AND picked.UpcomingDate IS NOT NULL
        AND (@OccasionFilter IS NULL OR @OccasionFilter = N'Anniversary')
        AND (
            @SearchTerm IS NULL
            OR c.FirstName LIKE N'%' + @SearchTerm + N'%'
            OR c.LastName LIKE N'%' + @SearchTerm + N'%'
            OR (
                @IncludeContactDetails = 1
                AND (
                    c.Phone LIKE N'%' + @SearchTerm + N'%'
                    OR c.Email LIKE N'%' + @SearchTerm + N'%'
                )
            )
        );

    SELECT COUNT(*) AS TotalRecords
    FROM #Occasions;

    SELECT
        FirstName,
        LastName,
        Phone,
        Email,
        Occasion,
        OccasionDate,
        EncryptedCustomerId
    FROM #Occasions
    ORDER BY
        CASE WHEN @SortName = N'FIRSTNAME' AND @SortDir = N'ASC' THEN FirstName END ASC,
        CASE WHEN @SortName = N'FIRSTNAME' AND @SortDir = N'DESC' THEN FirstName END DESC,
        CASE WHEN @SortName = N'LASTNAME' AND @SortDir = N'ASC' THEN LastName END ASC,
        CASE WHEN @SortName = N'LASTNAME' AND @SortDir = N'DESC' THEN LastName END DESC,
        CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'PHONE' AND @SortDir = N'ASC' THEN Phone END ASC,
        CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'PHONE' AND @SortDir = N'DESC' THEN Phone END DESC,
        CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'EMAIL' AND @SortDir = N'ASC' THEN Email END ASC,
        CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'EMAIL' AND @SortDir = N'DESC' THEN Email END DESC,
        CASE WHEN @SortName = N'OCCASION' AND @SortDir = N'ASC' THEN Occasion END ASC,
        CASE WHEN @SortName = N'OCCASION' AND @SortDir = N'DESC' THEN Occasion END DESC,
        CASE WHEN @SortName = N'OCCASIONDATE' AND @SortDir = N'ASC' THEN OccasionDate END ASC,
        CASE WHEN @SortName = N'OCCASIONDATE' AND @SortDir = N'DESC' THEN OccasionDate END DESC,
        FirstName ASC,
        EncryptedCustomerId ASC
    OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY;

    DROP TABLE #Occasions;
END
GO
