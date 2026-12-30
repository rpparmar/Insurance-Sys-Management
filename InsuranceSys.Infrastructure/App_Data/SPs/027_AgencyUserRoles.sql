-- Phase 08: one current agency role assignment per employee.
-- Creates dbo.AgencyUserRoles when it is missing.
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

IF OBJECT_ID(N'dbo.AgencyRolePermissions', N'U') IS NULL
BEGIN
    RAISERROR(N'027_AgencyUserRoles.sql requires dbo.AgencyRolePermissions. Run 026_AgencyRolePermissions.sql first.', 16, 1);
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
