-- Phase 08: one current agency role assignment per employee.
-- Creates dbo.AgencyUserRoles when it is missing and refreshes dbo.AgencyRole_GetAll so the Roles listing returns AssignedEmployees.
-- Requires dbo.AgencyRoles from 024_AgencyRoles.sql and dbo.AgencyPermissionAuditLog from 026_AgencyRolePermissions.sql.
-- Run 024, then 025, then 026, then this script on every existing tenant database.
-- Idempotent. Safe to re-run. Does not assign roles. Startup does not execute this script.
-- Does not change the Master database. UserId is the Master AgencyUsers.UserId and is not a foreign key.

IF OBJECT_ID(N'dbo.AgencyRoles', N'U') IS NULL
BEGIN
    RAISERROR(N'027_AgencyUserRoles.sql requires dbo.AgencyRoles. Run 024_AgencyRoles.sql first.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyPermissionAuditLog', N'U') IS NULL
BEGIN
    RAISERROR(N'027_AgencyUserRoles.sql requires dbo.AgencyPermissionAuditLog. Run 026_AgencyRolePermissions.sql first.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AgencyUserRoles
    (
        UserId int NOT NULL,
        RoleId int NOT NULL,
        AssignedByUserId int NOT NULL,
        AssignedOn datetime2(7) NOT NULL CONSTRAINT DF_AgencyUserRoles_AssignedOn DEFAULT (GETUTCDATE()),
        ModifiedByUserId int NULL,
        ModifiedOn datetime2(7) NULL,
        RowVersion rowversion NOT NULL,
        CONSTRAINT PK_AgencyUserRoles PRIMARY KEY CLUSTERED (UserId ASC),
        CONSTRAINT FK_AgencyUserRoles_AgencyRoles FOREIGN KEY (RoleId)
            REFERENCES dbo.AgencyRoles (RoleId)
            ON DELETE NO ACTION
            ON UPDATE NO ACTION
    );

    CREATE NONCLUSTERED INDEX IX_AgencyUserRoles_RoleId
        ON dbo.AgencyUserRoles (RoleId ASC);
END
GO

DECLARE @RequiredColumns TABLE
(
    ColumnName sysname NOT NULL
);

INSERT INTO @RequiredColumns (ColumnName)
VALUES
    (N'UserId'),
    (N'RoleId'),
    (N'AssignedByUserId'),
    (N'AssignedOn'),
    (N'ModifiedByUserId'),
    (N'ModifiedOn'),
    (N'RowVersion');

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND EXISTS (
        SELECT 1
        FROM @RequiredColumns AS required
        WHERE COL_LENGTH(N'dbo.AgencyUserRoles', required.ColumnName) IS NULL
    )
BEGIN
    RAISERROR(N'027_AgencyUserRoles.sql found an existing dbo.AgencyUserRoles table that is missing a required column. The script will not drop or recreate the table.', 16, 1);
    RETURN;
END

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.key_constraints
        WHERE name = N'PK_AgencyUserRoles'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserRoles')
    )
BEGIN
    RAISERROR(N'dbo.AgencyUserRoles exists without PK_AgencyUserRoles. Review the table before re-running 027_AgencyUserRoles.sql.', 16, 1);
    RETURN;
END

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND EXISTS (
        SELECT 1
        FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.AgencyUserRoles')
            AND name = N'UserId'
            AND is_identity = 1
    )
BEGIN
    RAISERROR(N'dbo.AgencyUserRoles.UserId is an identity column. UserId must store the existing Master AgencyUsers.UserId.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.foreign_keys
        WHERE name = N'FK_AgencyUserRoles_AgencyRoles'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserRoles')
    )
BEGIN
    ALTER TABLE dbo.AgencyUserRoles
        ADD CONSTRAINT FK_AgencyUserRoles_AgencyRoles FOREIGN KEY (RoleId)
            REFERENCES dbo.AgencyRoles (RoleId)
            ON DELETE NO ACTION
            ON UPDATE NO ACTION;
END
GO

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_AgencyUserRoles_RoleId'
            AND object_id = OBJECT_ID(N'dbo.AgencyUserRoles')
    )
BEGIN
    CREATE NONCLUSTERED INDEX IX_AgencyUserRoles_RoleId
        ON dbo.AgencyUserRoles (RoleId ASC);
END
GO

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.default_constraints
        WHERE name = N'DF_AgencyUserRoles_AssignedOn'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserRoles')
    )
BEGIN
    ALTER TABLE dbo.AgencyUserRoles
        ADD CONSTRAINT DF_AgencyUserRoles_AssignedOn DEFAULT (GETUTCDATE()) FOR AssignedOn;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[AgencyRole_GetAll]
	@PageNumber INT,
	@PageSize INT,
	@SearchTerm nvarchar(100) = N'',
	@SortExp nvarchar(50) = N'RoleName ASC'
AS
BEGIN
	SET NOCOUNT ON;

	IF @PageNumber IS NULL OR @PageNumber < 0 SET @PageNumber = 0;
	IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 10;

	DECLARE @SortToken nvarchar(50) = UPPER(LTRIM(RTRIM(ISNULL(@SortExp, N''))));
	DECLARE @SortName nvarchar(50) = LEFT(@SortToken, CHARINDEX(N' ', @SortToken + N' ') - 1);
	DECLARE @SortDir nvarchar(4) = CASE WHEN RIGHT(RTRIM(@SortToken), 4) = N'DESC' THEN N'DESC' ELSE N'ASC' END;
	DECLARE @OrderBy nvarchar(80) = CASE @SortName
		WHEN N'ROLENAME' THEN N'RoleName'
		WHEN N'DESCRIPTION' THEN N'Description'
		WHEN N'ISACTIVE' THEN N'IsActive'
		ELSE N''
	END;
	IF @OrderBy = N''
		SET @OrderBy = N'RoleName ASC, RoleId ASC';
	ELSE
		SET @OrderBy = @OrderBy + N' ' + @SortDir + N', RoleId ASC';

	DECLARE @sql nvarchar(max);
	DECLARE @params nvarchar(max) = N'@PageNumber INT, @PageSize INT, @SearchTerm nvarchar(100)';

	SELECT COUNT(*) AS TotalRecords
	FROM dbo.AgencyRoles
	WHERE ISNULL(IsDeleted, 0) = 0
		AND (
			@SearchTerm IS NULL
			OR LEN(LTRIM(RTRIM(@SearchTerm))) = 0
			OR RoleName LIKE N'%' + @SearchTerm + N'%'
			OR Description LIKE N'%' + @SearchTerm + N'%'
		);

	SET @sql = N'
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
			OR r.RoleName LIKE N''%'' + @SearchTerm + N''%''
			OR r.Description LIKE N''%'' + @SearchTerm + N''%''
		)
	ORDER BY ' + @OrderBy + N'
	OFFSET @PageNumber ROWS FETCH NEXT @PageSize ROWS ONLY';

	EXEC sp_executesql
		@sql,
		@params,
		@PageNumber = @PageNumber,
		@PageSize = @PageSize,
		@SearchTerm = @SearchTerm;
END
GO
