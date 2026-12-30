if object_ID('[dbo].[AgencyRole_GetAll]') is null
begin
exec('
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
		r.RoleId,
		r.RoleName,
		r.Description,
		r.IsActive,
		r.RowVersion,
		ISNULL(assigned.AssignedEmployees, 0) AS AssignedEmployees
	FROM dbo.AgencyRoles AS r
	LEFT JOIN (
		SELECT RoleId, COUNT(*) AS AssignedEmployees
		FROM dbo.AgencyUserRoles
		GROUP BY RoleId
	) AS assigned ON assigned.RoleId = r.RoleId
	WHERE ISNULL(r.IsDeleted, 0) = 0
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR r.RoleName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR r.Description LIKE N''''%'''' + @SearchTerm + N''''%''''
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
')
end
Else
begin
exec('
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
		r.RoleId,
		r.RoleName,
		r.Description,
		r.IsActive,
		r.RowVersion,
		ISNULL(assigned.AssignedEmployees, 0) AS AssignedEmployees
	FROM dbo.AgencyRoles AS r
	LEFT JOIN (
		SELECT RoleId, COUNT(*) AS AssignedEmployees
		FROM dbo.AgencyUserRoles
		GROUP BY RoleId
	) AS assigned ON assigned.RoleId = r.RoleId
	WHERE ISNULL(r.IsDeleted, 0) = 0
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR r.RoleName LIKE N''''%'''' + @SearchTerm + N''''%''''
			OR r.Description LIKE N''''%'''' + @SearchTerm + N''''%''''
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
')
end
