-- Phase 14: Permission-aware, parameterized Customer_GetAll stored procedure.
-- Safe to re-run on existing tenant databases.
-- Defaults @IncludeContactDetails and @IncludePolicyCount to 0 (fail-safe).
-- Do not modify historical numbered scripts or InsureSysManagement_Default.bak.

IF OBJECT_ID(N'[dbo].[Customer_GetAll]', N'P') IS NULL
BEGIN
    EXEC(N'CREATE PROCEDURE [dbo].[Customer_GetAll] AS BEGIN SET NOCOUNT ON; END');
END
GO

ALTER PROCEDURE [dbo].[Customer_GetAll]
    @PageNumber INT = 0,
    @PageSize INT = 10,
    @SearchTerm NVARCHAR(100) = N'',
    @SortExp NVARCHAR(50) = N'FirstName ASC',
    @StatusFilter VARCHAR(10) = '',
    @IncludeContactDetails BIT = 0,
    @IncludePolicyCount BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
    IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;
    IF @PageSize > 200 SET @PageSize = 200;

    SET @IncludeContactDetails = ISNULL(@IncludeContactDetails, 0);
    SET @IncludePolicyCount = ISNULL(@IncludePolicyCount, 0);
    SET @SearchTerm = NULLIF(LTRIM(RTRIM(ISNULL(@SearchTerm, N''))), N'');
    SET @StatusFilter = NULLIF(LTRIM(RTRIM(ISNULL(@StatusFilter, ''))), '');

    DECLARE @SortToken NVARCHAR(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''))));
    DECLARE @SortName NVARCHAR(50) = LEFT(@SortToken, CHARINDEX(N' ', @SortToken + N' ') - 1);
    DECLARE @SortDir NVARCHAR(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N'DESC' THEN N'DESC' ELSE N'ASC' END;

    IF @SortName NOT IN (N'FIRSTNAME', N'LASTNAME', N'DOB', N'ISACTIVE', N'EMAIL', N'PHONE', N'POLICYCOUNT')
        OR (@SortName IN (N'EMAIL', N'PHONE') AND @IncludeContactDetails <> 1)
        OR (@SortName = N'POLICYCOUNT' AND @IncludePolicyCount <> 1)
    BEGIN
        SET @SortName = N'FIRSTNAME';
        SET @SortDir = N'ASC';
    END;

    -- Escape LIKE wildcards inside @SearchTerm? Keep standard substring behavior;
    -- parameters prevent SQL injection completely.
    SELECT COUNT(*) AS TotalRecords
    FROM dbo.CustomersInfo AS Cust
    WHERE ISNULL(Cust.IsDeleted, 0) = 0
        AND (
            @SearchTerm IS NULL
            OR Cust.FirstName LIKE N'%' + @SearchTerm + N'%'
            OR Cust.LastName LIKE N'%' + @SearchTerm + N'%'
            OR (
                @IncludeContactDetails = 1
                AND (
                    Cust.Phone LIKE N'%' + @SearchTerm + N'%'
                    OR Cust.Email LIKE N'%' + @SearchTerm + N'%'
                )
            )
        )
        AND (
            @StatusFilter IS NULL
            OR (@StatusFilter = '1' AND ISNULL(Cust.IsActive, 0) = 1)
            OR (@StatusFilter = '0' AND ISNULL(Cust.IsActive, 0) = 0)
        );

    IF @IncludePolicyCount = 1
    BEGIN
        ;WITH CustomerRows AS (
            SELECT
                Cust.CustomerID,
                Cust.EncryptedCustomerId,
                Cust.FirstName,
                Cust.LastName,
                CASE WHEN @IncludeContactDetails = 1 THEN Cust.Phone ELSE CAST(NULL AS NVARCHAR(20)) END AS Phone,
                CASE WHEN @IncludeContactDetails = 1 THEN Cust.Email ELSE CAST(NULL AS NVARCHAR(100)) END AS Email,
                Cust.DOB,
                Cust.IsActive,
                COUNT(Plc.PolicyID) AS PolicyCount
            FROM dbo.CustomersInfo AS Cust
            LEFT JOIN dbo.PolicyDetails AS Plc
                ON Plc.CustomerID = Cust.CustomerID
                AND ISNULL(Plc.IsDeleted, 0) = 0
            WHERE ISNULL(Cust.IsDeleted, 0) = 0
                AND (
                    @SearchTerm IS NULL
                    OR Cust.FirstName LIKE N'%' + @SearchTerm + N'%'
                    OR Cust.LastName LIKE N'%' + @SearchTerm + N'%'
                    OR (
                        @IncludeContactDetails = 1
                        AND (
                            Cust.Phone LIKE N'%' + @SearchTerm + N'%'
                            OR Cust.Email LIKE N'%' + @SearchTerm + N'%'
                        )
                    )
                )
                AND (
                    @StatusFilter IS NULL
                    OR (@StatusFilter = '1' AND ISNULL(Cust.IsActive, 0) = 1)
                    OR (@StatusFilter = '0' AND ISNULL(Cust.IsActive, 0) = 0)
                )
            GROUP BY
                Cust.CustomerID,
                Cust.EncryptedCustomerId,
                Cust.FirstName,
                Cust.LastName,
                CASE WHEN @IncludeContactDetails = 1 THEN Cust.Phone ELSE CAST(NULL AS NVARCHAR(20)) END,
                CASE WHEN @IncludeContactDetails = 1 THEN Cust.Email ELSE CAST(NULL AS NVARCHAR(100)) END,
                Cust.DOB,
                Cust.IsActive
        )
        SELECT
            EncryptedCustomerId,
            FirstName,
            LastName,
            Phone,
            Email,
            DOB,
            IsActive,
            PolicyCount
        FROM CustomerRows
        ORDER BY
            CASE WHEN @SortName = N'FIRSTNAME' AND @SortDir = N'ASC' THEN FirstName END ASC,
            CASE WHEN @SortName = N'FIRSTNAME' AND @SortDir = N'DESC' THEN FirstName END DESC,
            CASE WHEN @SortName = N'LASTNAME' AND @SortDir = N'ASC' THEN LastName END ASC,
            CASE WHEN @SortName = N'LASTNAME' AND @SortDir = N'DESC' THEN LastName END DESC,
            CASE WHEN @SortName = N'DOB' AND @SortDir = N'ASC' THEN DOB END ASC,
            CASE WHEN @SortName = N'DOB' AND @SortDir = N'DESC' THEN DOB END DESC,
            CASE WHEN @SortName = N'ISACTIVE' AND @SortDir = N'ASC' THEN ISNULL(IsActive, 0) END ASC,
            CASE WHEN @SortName = N'ISACTIVE' AND @SortDir = N'DESC' THEN ISNULL(IsActive, 0) END DESC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'EMAIL' AND @SortDir = N'ASC' THEN Email END ASC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'EMAIL' AND @SortDir = N'DESC' THEN Email END DESC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'PHONE' AND @SortDir = N'ASC' THEN Phone END ASC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'PHONE' AND @SortDir = N'DESC' THEN Phone END DESC,
            CASE WHEN @SortName = N'POLICYCOUNT' AND @SortDir = N'ASC' THEN PolicyCount END ASC,
            CASE WHEN @SortName = N'POLICYCOUNT' AND @SortDir = N'DESC' THEN PolicyCount END DESC,
            CustomerID ASC
        OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY;
    END
    ELSE
    BEGIN
        SELECT
            Cust.EncryptedCustomerId,
            Cust.FirstName,
            Cust.LastName,
            CASE WHEN @IncludeContactDetails = 1 THEN Cust.Phone ELSE CAST(NULL AS NVARCHAR(20)) END AS Phone,
            CASE WHEN @IncludeContactDetails = 1 THEN Cust.Email ELSE CAST(NULL AS NVARCHAR(100)) END AS Email,
            Cust.DOB,
            Cust.IsActive,
            CAST(0 AS INT) AS PolicyCount
        FROM dbo.CustomersInfo AS Cust
        WHERE ISNULL(Cust.IsDeleted, 0) = 0
            AND (
                @SearchTerm IS NULL
                OR Cust.FirstName LIKE N'%' + @SearchTerm + N'%'
                OR Cust.LastName LIKE N'%' + @SearchTerm + N'%'
                OR (
                    @IncludeContactDetails = 1
                    AND (
                        Cust.Phone LIKE N'%' + @SearchTerm + N'%'
                        OR Cust.Email LIKE N'%' + @SearchTerm + N'%'
                    )
                )
            )
            AND (
                @StatusFilter IS NULL
                OR (@StatusFilter = '1' AND ISNULL(Cust.IsActive, 0) = 1)
                OR (@StatusFilter = '0' AND ISNULL(Cust.IsActive, 0) = 0)
            )
        ORDER BY
            CASE WHEN @SortName = N'FIRSTNAME' AND @SortDir = N'ASC' THEN Cust.FirstName END ASC,
            CASE WHEN @SortName = N'FIRSTNAME' AND @SortDir = N'DESC' THEN Cust.FirstName END DESC,
            CASE WHEN @SortName = N'LASTNAME' AND @SortDir = N'ASC' THEN Cust.LastName END ASC,
            CASE WHEN @SortName = N'LASTNAME' AND @SortDir = N'DESC' THEN Cust.LastName END DESC,
            CASE WHEN @SortName = N'DOB' AND @SortDir = N'ASC' THEN Cust.DOB END ASC,
            CASE WHEN @SortName = N'DOB' AND @SortDir = N'DESC' THEN Cust.DOB END DESC,
            CASE WHEN @SortName = N'ISACTIVE' AND @SortDir = N'ASC' THEN ISNULL(Cust.IsActive, 0) END ASC,
            CASE WHEN @SortName = N'ISACTIVE' AND @SortDir = N'DESC' THEN ISNULL(Cust.IsActive, 0) END DESC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'EMAIL' AND @SortDir = N'ASC' THEN Cust.Email END ASC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'EMAIL' AND @SortDir = N'DESC' THEN Cust.Email END DESC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'PHONE' AND @SortDir = N'ASC' THEN Cust.Phone END ASC,
            CASE WHEN @IncludeContactDetails = 1 AND @SortName = N'PHONE' AND @SortDir = N'DESC' THEN Cust.Phone END DESC,
            Cust.CustomerID ASC
        OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY;
    END
END
GO
