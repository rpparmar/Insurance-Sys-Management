-- Adds dashboard sales-chart period data and today's lead follow-ups.
-- Safe to re-run. Do not edit InsureSysManagement_Default.bak.
-- Procedure text is applied with CREATE OR ALTER. The same procedures are created by 001_TenentDB_Schema.sql for a new tenant.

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

DECLARE @SalesChartSql nvarchar(max) =
    N'CREATE OR ALTER PROCEDURE [dbo].[Dashboard_SalesChart_Get]' + NCHAR(10) +
    N'    @RangeStart date,' + NCHAR(10) +
    N'    @RangeEnd date,' + NCHAR(10) +
    N'    @Granularity nvarchar(5)' + NCHAR(10) +
    N'AS' + NCHAR(10) +
    N'BEGIN' + NCHAR(10) +
    N'    SET NOCOUNT ON;' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    -- Gross premium by insurance type and by company for one dashboard chart period.' + NCHAR(10) +
    N'    -- Anything other than Day is treated as Month. No dynamic SQL.' + NCHAR(10) +
    N'    -- No AgencyId parameter. This procedure reads only the current tenant database.' + NCHAR(10) +
    N'    DECLARE @UseDay bit = CASE WHEN @Granularity = N''Day'' THEN 1 ELSE 0 END;' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    IF OBJECT_ID(N''tempdb..#ActivePolicies'') IS NOT NULL' + NCHAR(10) +
    N'        DROP TABLE #ActivePolicies;' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    SELECT' + NCHAR(10) +
    N'        CAST(pd.PolicyStartDate AS date) AS PolicyStartDate,' + NCHAR(10) +
    N'        pd.GrosssPremium,' + NCHAR(10) +
    N'        pd.InsuranceTypeID,' + NCHAR(10) +
    N'        pd.Company' + NCHAR(10) +
    N'    INTO #ActivePolicies' + NCHAR(10) +
    N'    FROM dbo.PolicyDetails AS pd' + NCHAR(10) +
    N'    INNER JOIN dbo.CustomersInfo AS c ON c.CustomerID = pd.CustomerID' + NCHAR(10) +
    N'    WHERE ISNULL(c.IsActive, 0) = 1' + NCHAR(10) +
    N'        AND ISNULL(c.IsDeleted, 0) = 0' + NCHAR(10) +
    N'        AND ISNULL(pd.IsActive, 0) = 1' + NCHAR(10) +
    N'        AND ISNULL(pd.IsDeleted, 0) = 0;' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    SELECT' + NCHAR(10) +
    N'        CASE' + NCHAR(10) +
    N'            WHEN @UseDay = 1 THEN ap.PolicyStartDate' + NCHAR(10) +
    N'            ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)' + NCHAR(10) +
    N'        END AS BucketStart,' + NCHAR(10) +
    N'        CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150)) AS SeriesName,' + NCHAR(10) +
    N'        CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium' + NCHAR(10) +
    N'    FROM #ActivePolicies AS ap' + NCHAR(10) +
    N'    INNER JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = ap.InsuranceTypeID' + NCHAR(10) +
    N'    WHERE ap.PolicyStartDate >= @RangeStart' + NCHAR(10) +
    N'        AND ap.PolicyStartDate < @RangeEnd' + NCHAR(10) +
    N'        AND NULLIF(LTRIM(RTRIM(it.InsuranceType)), N'''') IS NOT NULL' + NCHAR(10) +
    N'    GROUP BY' + NCHAR(10) +
    N'        CASE' + NCHAR(10) +
    N'            WHEN @UseDay = 1 THEN ap.PolicyStartDate' + NCHAR(10) +
    N'            ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)' + NCHAR(10) +
    N'        END,' + NCHAR(10) +
    N'        CAST(LTRIM(RTRIM(it.InsuranceType)) AS nvarchar(150))' + NCHAR(10) +
    N'    HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    SELECT' + NCHAR(10) +
    N'        CASE' + NCHAR(10) +
    N'            WHEN @UseDay = 1 THEN ap.PolicyStartDate' + NCHAR(10) +
    N'            ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)' + NCHAR(10) +
    N'        END AS BucketStart,' + NCHAR(10) +
    N'        CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100)) AS SeriesName,' + NCHAR(10) +
    N'        CAST(SUM(ISNULL(ap.GrosssPremium, 0)) AS decimal(18, 2)) AS Premium' + NCHAR(10) +
    N'    FROM #ActivePolicies AS ap' + NCHAR(10) +
    N'    INNER JOIN dbo.CompanyMaster AS cm ON cm.CompanyID = ap.Company' + NCHAR(10) +
    N'    WHERE ap.PolicyStartDate >= @RangeStart' + NCHAR(10) +
    N'        AND ap.PolicyStartDate < @RangeEnd' + NCHAR(10) +
    N'        AND NULLIF(LTRIM(RTRIM(cm.CompanyName)), N'''') IS NOT NULL' + NCHAR(10) +
    N'    GROUP BY' + NCHAR(10) +
    N'        CASE' + NCHAR(10) +
    N'            WHEN @UseDay = 1 THEN ap.PolicyStartDate' + NCHAR(10) +
    N'            ELSE DATEFROMPARTS(YEAR(ap.PolicyStartDate), MONTH(ap.PolicyStartDate), 1)' + NCHAR(10) +
    N'        END,' + NCHAR(10) +
    N'        CAST(LTRIM(RTRIM(cm.CompanyName)) AS nvarchar(100))' + NCHAR(10) +
    N'    HAVING SUM(ISNULL(ap.GrosssPremium, 0)) <> 0;' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    DROP TABLE #ActivePolicies;' + NCHAR(10) +
    N'END';
EXEC sys.sp_executesql @SalesChartSql;
GO

DECLARE @LeadFollowUpSql nvarchar(max) =
    N'CREATE OR ALTER PROCEDURE [dbo].[Dashboard_LeadFollowUps_GetAll]' + NCHAR(10) +
    N'    @PageNumber INT,' + NCHAR(10) +
    N'    @PageSize INT,' + NCHAR(10) +
    N'    @SearchTerm nvarchar(100) = N'''',' + NCHAR(10) +
    N'    @SortExp nvarchar(50) = N''NextFollowUpDate ASC'',' + NCHAR(10) +
    N'    @AsOfDate date' + NCHAR(10) +
    N'AS' + NCHAR(10) +
    N'BEGIN' + NCHAR(10) +
    N'    SET NOCOUNT ON;' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    -- Leads whose next follow-up falls on the Kolkata as-of date.' + NCHAR(10) +
    N'    -- Converted and deleted leads are excluded. IsActive is not filtered, matching Lead_GetAll.' + NCHAR(10) +
    N'    -- The lead list is agency-wide, so this grid is not filtered by AssignedTo or CreatedByUserId.' + NCHAR(10) +
    N'    IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;' + NCHAR(10) +
    N'    IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;' + NCHAR(10) +
    N'    DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));' + NCHAR(10) +
    N'    DECLARE @SortName nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);' + NCHAR(10) +
    N'    DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;' + NCHAR(10) +
    N'    DECLARE @OrderBy nvarchar(80) = CASE @SortName' + NCHAR(10) +
    N'        WHEN N''FIRSTNAME'' THEN N''FirstName''' + NCHAR(10) +
    N'        WHEN N''LASTNAME'' THEN N''LastName''' + NCHAR(10) +
    N'        WHEN N''PHONENUMBER'' THEN N''PhoneNumber''' + NCHAR(10) +
    N'        WHEN N''EMAIL'' THEN N''Email''' + NCHAR(10) +
    N'        WHEN N''POLICYTYPE'' THEN N''PolicyType''' + NCHAR(10) +
    N'        WHEN N''LEADSOURCE'' THEN N''LeadSource''' + NCHAR(10) +
    N'        WHEN N''LEADSTATUS'' THEN N''LeadStatus''' + NCHAR(10) +
    N'        WHEN N''INQUIRYDATE'' THEN N''InquiryDate''' + NCHAR(10) +
    N'        WHEN N''NEXTFOLLOWUPDATE'' THEN N''NextFollowUpDate''' + NCHAR(10) +
    N'        ELSE N''''' + NCHAR(10) +
    N'    END;' + NCHAR(10) +
    N'    IF @OrderBy = N''''' + NCHAR(10) +
    N'        SET @OrderBy = N''NextFollowUpDate ASC, FirstName ASC'';' + NCHAR(10) +
    N'    ELSE' + NCHAR(10) +
    N'        SET @OrderBy = @OrderBy + N'' '' + @SortDir;' + NCHAR(10) +
    N'    DECLARE @sql nvarchar(max);' + NCHAR(10) +
    N'    DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100), @AsOfDate date'';' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    SELECT COUNT(*) AS TotalRecords' + NCHAR(10) +
    N'    FROM dbo.LeadManagement AS lead' + NCHAR(10) +
    N'    LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = lead.PolicyTypeID' + NCHAR(10) +
    N'    LEFT JOIN dbo.LeadStatus AS ls ON ls.LeadStatusID = lead.LeadStatus' + NCHAR(10) +
    N'    WHERE lead.NextFollowUpDate IS NOT NULL' + NCHAR(10) +
    N'        AND lead.NextFollowUpDate >= @AsOfDate' + NCHAR(10) +
    N'        AND lead.NextFollowUpDate < DATEADD(day, 1, @AsOfDate)' + NCHAR(10) +
    N'        AND ISNULL(lead.IsDeleted, 0) <> 1' + NCHAR(10) +
    N'        AND lead.ConvertedCustomerID IS NULL' + NCHAR(10) +
    N'        AND (' + NCHAR(10) +
    N'            @SearchTerm IS NULL' + NCHAR(10) +
    N'            OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0' + NCHAR(10) +
    N'            OR lead.FirstName LIKE N''%'' + @SearchTerm + N''%''' + NCHAR(10) +
    N'            OR lead.LastName LIKE N''%'' + @SearchTerm + N''%''' + NCHAR(10) +
    N'            OR lead.PhoneNumber LIKE N''%'' + @SearchTerm + N''%''' + NCHAR(10) +
    N'            OR lead.Email LIKE N''%'' + @SearchTerm + N''%''' + NCHAR(10) +
    N'        );' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    SET @sql = N''' + NCHAR(10) +
    N'    SELECT' + NCHAR(10) +
    N'        lead.FirstName,' + NCHAR(10) +
    N'        lead.LastName,' + NCHAR(10) +
    N'        lead.PhoneNumber,' + NCHAR(10) +
    N'        lead.Email,' + NCHAR(10) +
    N'        it.InsuranceType AS PolicyType,' + NCHAR(10) +
    N'        lead.LeadSource,' + NCHAR(10) +
    N'        ls.LeadStatus,' + NCHAR(10) +
    N'        lead.InquiryDate,' + NCHAR(10) +
    N'        lead.NextFollowUpDate,' + NCHAR(10) +
    N'        lead.Notes' + NCHAR(10) +
    N'    FROM dbo.LeadManagement AS lead' + NCHAR(10) +
    N'    LEFT JOIN dbo.InsuranceTypeMaster AS it ON it.InsuranceTypeId = lead.PolicyTypeID' + NCHAR(10) +
    N'    LEFT JOIN dbo.LeadStatus AS ls ON ls.LeadStatusID = lead.LeadStatus' + NCHAR(10) +
    N'    WHERE lead.NextFollowUpDate IS NOT NULL' + NCHAR(10) +
    N'        AND lead.NextFollowUpDate >= @AsOfDate' + NCHAR(10) +
    N'        AND lead.NextFollowUpDate < DATEADD(day, 1, @AsOfDate)' + NCHAR(10) +
    N'        AND ISNULL(lead.IsDeleted, 0) <> 1' + NCHAR(10) +
    N'        AND lead.ConvertedCustomerID IS NULL' + NCHAR(10) +
    N'        AND (' + NCHAR(10) +
    N'            @SearchTerm IS NULL' + NCHAR(10) +
    N'            OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0' + NCHAR(10) +
    N'            OR lead.FirstName LIKE N''''%'''' + @SearchTerm + N''''%''''' + NCHAR(10) +
    N'            OR lead.LastName LIKE N''''%'''' + @SearchTerm + N''''%''''' + NCHAR(10) +
    N'            OR lead.PhoneNumber LIKE N''''%'''' + @SearchTerm + N''''%''''' + NCHAR(10) +
    N'            OR lead.Email LIKE N''''%'''' + @SearchTerm + N''''%''''' + NCHAR(10) +
    N'        )' + NCHAR(10) +
    N'    ORDER BY '' + @OrderBy + N''' + NCHAR(10) +
    N'    OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY'';' + NCHAR(10) +
    N'' + NCHAR(10) +
    N'    EXEC sp_executesql' + NCHAR(10) +
    N'        @sql,' + NCHAR(10) +
    N'        @params,' + NCHAR(10) +
    N'        @PageNumber = @PageNumber,' + NCHAR(10) +
    N'        @PageSize = @PageSize,' + NCHAR(10) +
    N'        @SearchTerm = @SearchTerm,' + NCHAR(10) +
    N'        @AsOfDate = @AsOfDate;' + NCHAR(10) +
    N'END';
EXEC sys.sp_executesql @LeadFollowUpSql;
GO
