-- Idempotent tenant script: agency-defined business roles.
-- Creates dbo.AgencyRoles and dbo.AgencyRole_GetAll when they are missing.
-- No AgencyID column: the tenant database is the isolation boundary.
-- No seed rows. Run on every existing tenant database. Safe to re-run.

IF OBJECT_ID(N'dbo.AgencyRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AgencyRoles
    (
        RoleId int IDENTITY(1,1) NOT NULL,
        RoleName nvarchar(100) NOT NULL,
        Description nvarchar(500) NULL,
        IsActive bit NOT NULL,
        IsDeleted bit NOT NULL,
        CreatedByUserId int NOT NULL,
        CreatedOn datetime2(7) NOT NULL,
        ModifiedByUserId int NULL,
        ModifiedOn datetime2(7) NULL,
        RowVersion rowversion NOT NULL,
        CONSTRAINT PK_AgencyRoles PRIMARY KEY CLUSTERED (RoleId ASC),
        CONSTRAINT CK_AgencyRoles_RoleName_NotBlank CHECK (LEN(LTRIM(RTRIM(RoleName))) > 0)
    );

    ALTER TABLE dbo.AgencyRoles
        ADD CONSTRAINT DF_AgencyRoles_IsActive DEFAULT ((1)) FOR IsActive;
    ALTER TABLE dbo.AgencyRoles
        ADD CONSTRAINT DF_AgencyRoles_IsDeleted DEFAULT ((0)) FOR IsDeleted;
END
GO

IF OBJECT_ID(N'dbo.AgencyRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE name = N'CK_AgencyRoles_RoleName_NotBlank'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyRoles')
    )
BEGIN
    ALTER TABLE dbo.AgencyRoles
        ADD CONSTRAINT CK_AgencyRoles_RoleName_NotBlank CHECK (LEN(LTRIM(RTRIM(RoleName))) > 0);
END
GO

IF OBJECT_ID(N'dbo.AgencyRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.default_constraints
        WHERE name = N'DF_AgencyRoles_IsActive'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyRoles')
    )
BEGIN
    ALTER TABLE dbo.AgencyRoles
        ADD CONSTRAINT DF_AgencyRoles_IsActive DEFAULT ((1)) FOR IsActive;
END
GO

IF OBJECT_ID(N'dbo.AgencyRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.default_constraints
        WHERE name = N'DF_AgencyRoles_IsDeleted'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyRoles')
    )
BEGIN
    ALTER TABLE dbo.AgencyRoles
        ADD CONSTRAINT DF_AgencyRoles_IsDeleted DEFAULT ((0)) FOR IsDeleted;
END
GO

IF OBJECT_ID(N'dbo.AgencyRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'UX_AgencyRoles_RoleName_NotDeleted'
            AND object_id = OBJECT_ID(N'dbo.AgencyRoles')
    )
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_AgencyRoles_RoleName_NotDeleted
        ON dbo.AgencyRoles (RoleName ASC)
        WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'dbo.AgencyRole_GetAll', N'P') IS NULL
BEGIN
    EXEC(N'
CREATE PROCEDURE [dbo].[AgencyRole_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''RoleName ASC''
AS
BEGIN
	SET NOCOUNT ON;

	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;

	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortName nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;
	DECLARE @OrderBy nvarchar(80) = CASE @SortName
		WHEN N''ROLENAME'' THEN N''RoleName''
		WHEN N''DESCRIPTION'' THEN N''Description''
		WHEN N''ISACTIVE'' THEN N''IsActive''
		ELSE N''''
	END;
	IF @OrderBy = N''''
		SET @OrderBy = N''RoleName ASC, RoleId ASC'';
	ELSE
		SET @OrderBy = @OrderBy + N'' '' + @SortDir + N'', RoleId ASC'';

	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100)'';

	SELECT COUNT(*) AS TotalRecords
	FROM dbo.AgencyRoles
	WHERE ISNULL(IsDeleted, 0) = 0
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR RoleName LIKE N''%'' + @SearchTerm + N''%''
			OR Description LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		RoleId,
		RoleName,
		Description,
		IsActive
	FROM dbo.AgencyRoles
	WHERE ISNULL(IsDeleted, 0) = 0
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR RoleName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR Description LIKE N''''%'''' + @SearchTerm + N''''%''''
		)
	ORDER BY '' + @OrderBy + N''
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY'';

	EXEC sp_executesql
		@sql,
		@params,
		@PageNumber = @PageNumber,
		@PageSize = @PageSize,
		@SearchTerm = @SearchTerm;
END
');
END
ELSE
BEGIN
    EXEC(N'
ALTER PROCEDURE [dbo].[AgencyRole_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'''',
	@SortExp nvarchar(50) = N''RoleName ASC''
AS
BEGIN
	SET NOCOUNT ON;

	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;

	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''''))));
	DECLARE @SortName nvarchar(50) = LEFT(@SortToken, CHARINDEX(N'' '', @SortToken + N'' '') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N''DESC'' THEN N''DESC'' ELSE N''ASC'' END;
	DECLARE @OrderBy nvarchar(80) = CASE @SortName
		WHEN N''ROLENAME'' THEN N''RoleName''
		WHEN N''DESCRIPTION'' THEN N''Description''
		WHEN N''ISACTIVE'' THEN N''IsActive''
		ELSE N''''
	END;
	IF @OrderBy = N''''
		SET @OrderBy = N''RoleName ASC, RoleId ASC'';
	ELSE
		SET @OrderBy = @OrderBy + N'' '' + @SortDir + N'', RoleId ASC'';

	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N''@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100)'';

	SELECT COUNT(*) AS TotalRecords
	FROM dbo.AgencyRoles
	WHERE ISNULL(IsDeleted, 0) = 0
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR RoleName LIKE N''%'' + @SearchTerm + N''%''
			OR Description LIKE N''%'' + @SearchTerm + N''%''
		);

	SET @sql = N''
	SELECT
		RoleId,
		RoleName,
		Description,
		IsActive
	FROM dbo.AgencyRoles
	WHERE ISNULL(IsDeleted, 0) = 0
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR RoleName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR Description LIKE N''''%'''' + @SearchTerm + N''''%''''
		)
	ORDER BY '' + @OrderBy + N''
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY'';

	EXEC sp_executesql
		@sql,
		@params,
		@PageNumber = @PageNumber,
		@PageSize = @PageSize,
		@SearchTerm = @SearchTerm;
END
');
END
GO
