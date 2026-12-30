-- Phase 05: role permission grants and permission-change audit history.
-- Creates dbo.AgencyRolePermissions and dbo.AgencyPermissionAuditLog when they are missing.
-- Requires dbo.AgencyRoles from 024_AgencyRoles.sql. Run 024, then 025, then this script.
-- Idempotent. Safe to re-run. Does not seed grants. Startup does not execute this script.
-- Existing restored tenant databases must apply this script by hand.

IF OBJECT_ID(N'dbo.AgencyRoles', N'U') IS NULL
BEGIN
    RAISERROR(N'026_AgencyRolePermissions.sql requires dbo.AgencyRoles. Run 024_AgencyRoles.sql first.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyRolePermissions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AgencyRolePermissions
    (
        RoleId int NOT NULL,
        PermissionCode varchar(120) COLLATE Latin1_General_CI_AS NOT NULL,
        GrantedByUserId int NOT NULL,
        GrantedOn datetime2(7) NOT NULL CONSTRAINT DF_AgencyRolePermissions_GrantedOn DEFAULT (GETUTCDATE()),
        CONSTRAINT PK_AgencyRolePermissions PRIMARY KEY CLUSTERED (RoleId ASC, PermissionCode ASC),
        CONSTRAINT FK_AgencyRolePermissions_AgencyRoles FOREIGN KEY (RoleId)
            REFERENCES dbo.AgencyRoles (RoleId)
            ON DELETE NO ACTION
            ON UPDATE NO ACTION,
        CONSTRAINT CK_AgencyRolePermissions_PermissionCode_NotBlank CHECK (LEN(LTRIM(RTRIM(PermissionCode))) > 0)
    );
END
GO

IF OBJECT_ID(N'dbo.AgencyPermissionAuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AgencyPermissionAuditLog
    (
        AuditId bigint IDENTITY(1,1) NOT NULL,
        ChangeSetId uniqueidentifier NOT NULL,
        RoleId int NULL,
        TargetUserId int NULL,
        PermissionCode varchar(120) COLLATE Latin1_General_CI_AS NULL,
        ActionType varchar(50) NOT NULL,
        PreviousValue nvarchar(500) NULL,
        NewValue nvarchar(500) NULL,
        ChangedByUserId int NOT NULL,
        ChangedOn datetime2(7) NOT NULL CONSTRAINT DF_AgencyPermissionAuditLog_ChangedOn DEFAULT (GETUTCDATE()),
        CONSTRAINT PK_AgencyPermissionAuditLog PRIMARY KEY CLUSTERED (AuditId ASC)
    );

    CREATE NONCLUSTERED INDEX IX_AgencyPermissionAuditLog_RoleId_ChangedOn
        ON dbo.AgencyPermissionAuditLog (RoleId ASC, ChangedOn ASC);
END
GO

DECLARE @RequiredColumns TABLE
(
    TableName sysname NOT NULL,
    ColumnName sysname NOT NULL
);

INSERT INTO @RequiredColumns (TableName, ColumnName)
VALUES
    (N'dbo.AgencyRolePermissions', N'RoleId'),
    (N'dbo.AgencyRolePermissions', N'PermissionCode'),
    (N'dbo.AgencyRolePermissions', N'GrantedByUserId'),
    (N'dbo.AgencyRolePermissions', N'GrantedOn'),
    (N'dbo.AgencyPermissionAuditLog', N'AuditId'),
    (N'dbo.AgencyPermissionAuditLog', N'ChangeSetId'),
    (N'dbo.AgencyPermissionAuditLog', N'RoleId'),
    (N'dbo.AgencyPermissionAuditLog', N'TargetUserId'),
    (N'dbo.AgencyPermissionAuditLog', N'PermissionCode'),
    (N'dbo.AgencyPermissionAuditLog', N'ActionType'),
    (N'dbo.AgencyPermissionAuditLog', N'PreviousValue'),
    (N'dbo.AgencyPermissionAuditLog', N'NewValue'),
    (N'dbo.AgencyPermissionAuditLog', N'ChangedByUserId'),
    (N'dbo.AgencyPermissionAuditLog', N'ChangedOn');

IF EXISTS (
    SELECT 1
    FROM @RequiredColumns AS required
    WHERE OBJECT_ID(required.TableName, N'U') IS NOT NULL
        AND COL_LENGTH(required.TableName, required.ColumnName) IS NULL
)
BEGIN
    RAISERROR(N'026_AgencyRolePermissions.sql found an existing permission table that is missing a required column. The script will not drop or recreate tables.', 16, 1);
    RETURN;
END

IF OBJECT_ID(N'dbo.AgencyRolePermissions', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.key_constraints
        WHERE name = N'PK_AgencyRolePermissions'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyRolePermissions')
    )
BEGIN
    RAISERROR(N'dbo.AgencyRolePermissions exists without PK_AgencyRolePermissions. Review the table before re-running 026_AgencyRolePermissions.sql.', 16, 1);
    RETURN;
END

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id IN (OBJECT_ID(N'dbo.AgencyRolePermissions'), OBJECT_ID(N'dbo.AgencyPermissionAuditLog'))
        AND name = N'PermissionCode'
        AND collation_name IS NOT NULL
        AND collation_name NOT LIKE N'%_CI_%'
)
BEGIN
    RAISERROR(N'PermissionCode is not case-insensitive on an existing permission table. Review the table before re-running 026_AgencyRolePermissions.sql.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyRolePermissions', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.foreign_keys
        WHERE name = N'FK_AgencyRolePermissions_AgencyRoles'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyRolePermissions')
    )
BEGIN
    ALTER TABLE dbo.AgencyRolePermissions
        ADD CONSTRAINT FK_AgencyRolePermissions_AgencyRoles FOREIGN KEY (RoleId)
            REFERENCES dbo.AgencyRoles (RoleId)
            ON DELETE NO ACTION
            ON UPDATE NO ACTION;
END
GO

IF OBJECT_ID(N'dbo.AgencyRolePermissions', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE name = N'CK_AgencyRolePermissions_PermissionCode_NotBlank'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyRolePermissions')
    )
BEGIN
    ALTER TABLE dbo.AgencyRolePermissions
        ADD CONSTRAINT CK_AgencyRolePermissions_PermissionCode_NotBlank CHECK (LEN(LTRIM(RTRIM(PermissionCode))) > 0);
END
GO

IF OBJECT_ID(N'dbo.AgencyRolePermissions', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.default_constraints
        WHERE name = N'DF_AgencyRolePermissions_GrantedOn'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyRolePermissions')
    )
BEGIN
    ALTER TABLE dbo.AgencyRolePermissions
        ADD CONSTRAINT DF_AgencyRolePermissions_GrantedOn DEFAULT (GETUTCDATE()) FOR GrantedOn;
END
GO

IF OBJECT_ID(N'dbo.AgencyPermissionAuditLog', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_AgencyPermissionAuditLog_RoleId_ChangedOn'
            AND object_id = OBJECT_ID(N'dbo.AgencyPermissionAuditLog')
    )
BEGIN
    CREATE NONCLUSTERED INDEX IX_AgencyPermissionAuditLog_RoleId_ChangedOn
        ON dbo.AgencyPermissionAuditLog (RoleId ASC, ChangedOn ASC);
END
GO

IF OBJECT_ID(N'dbo.AgencyPermissionAuditLog', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.default_constraints
        WHERE name = N'DF_AgencyPermissionAuditLog_ChangedOn'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyPermissionAuditLog')
    )
BEGIN
    ALTER TABLE dbo.AgencyPermissionAuditLog
        ADD CONSTRAINT DF_AgencyPermissionAuditLog_ChangedOn DEFAULT (GETUTCDATE()) FOR ChangedOn;
END
GO
