-- Phase 10: employee-level permission overrides.
-- Creates dbo.AgencyUserPermissionOverrides when it is missing.
-- Adds dbo.AgencyUserRoles.OverrideRevision for collection concurrency when that column is missing.
-- Requires dbo.AgencyUserRoles from 027_AgencyUserRoles.sql and dbo.AgencyPermissionAuditLog from 026_AgencyRolePermissions.sql.
-- Run 024, then 025, then 026, then 027, then this script on every existing tenant database.
-- Idempotent. Safe to re-run. Does not seed overrides. Startup does not execute this script.
-- Does not change the Master database. UserId is the Master AgencyUsers.UserId and is not a cross-database foreign key.
-- Audit ActionType has no check constraint, so EmployeePermissionAllowed and related names need no extra audit table change.

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NULL
BEGIN
    RAISERROR(N'028_AgencyUserPermissionOverrides.sql requires dbo.AgencyUserRoles. Run 027_AgencyUserRoles.sql first.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyPermissionAuditLog', N'U') IS NULL
BEGIN
    RAISERROR(N'028_AgencyUserPermissionOverrides.sql requires dbo.AgencyPermissionAuditLog. Run 026_AgencyRolePermissions.sql first.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND COL_LENGTH(N'dbo.AgencyUserRoles', N'OverrideRevision') IS NULL
BEGIN
    ALTER TABLE dbo.AgencyUserRoles
        ADD OverrideRevision bigint NOT NULL CONSTRAINT DF_AgencyUserRoles_OverrideRevision DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND COL_LENGTH(N'dbo.AgencyUserRoles', N'OverrideRevision') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.default_constraints
        WHERE name = N'DF_AgencyUserRoles_OverrideRevision'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserRoles')
    )
BEGIN
    ALTER TABLE dbo.AgencyUserRoles
        ADD CONSTRAINT DF_AgencyUserRoles_OverrideRevision DEFAULT (0) FOR OverrideRevision;
END
GO

IF OBJECT_ID(N'dbo.AgencyUserPermissionOverrides', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AgencyUserPermissionOverrides
    (
        UserId int NOT NULL,
        PermissionCode varchar(120) COLLATE Latin1_General_CI_AS NOT NULL,
        IsAllowed bit NOT NULL,
        CreatedByUserId int NOT NULL,
        CreatedOn datetime2(7) NOT NULL CONSTRAINT DF_AgencyUserPermissionOverrides_CreatedOn DEFAULT (GETUTCDATE()),
        ModifiedByUserId int NULL,
        ModifiedOn datetime2(7) NULL,
        RowVersion rowversion NOT NULL,
        CONSTRAINT PK_AgencyUserPermissionOverrides PRIMARY KEY CLUSTERED (UserId ASC, PermissionCode ASC),
        CONSTRAINT FK_AgencyUserPermissionOverrides_AgencyUserRoles FOREIGN KEY (UserId)
            REFERENCES dbo.AgencyUserRoles (UserId)
            ON DELETE NO ACTION
            ON UPDATE NO ACTION,
        CONSTRAINT CK_AgencyUserPermissionOverrides_PermissionCode_NotBlank CHECK (LEN(LTRIM(RTRIM(PermissionCode))) > 0)
    );
END
GO

DECLARE @RequiredOverrideColumns TABLE
(
    ColumnName sysname NOT NULL
);

INSERT INTO @RequiredOverrideColumns (ColumnName)
VALUES
    (N'UserId'),
    (N'PermissionCode'),
    (N'IsAllowed'),
    (N'CreatedByUserId'),
    (N'CreatedOn'),
    (N'ModifiedByUserId'),
    (N'ModifiedOn'),
    (N'RowVersion');

IF OBJECT_ID(N'dbo.AgencyUserPermissionOverrides', N'U') IS NOT NULL
    AND EXISTS (
        SELECT 1
        FROM @RequiredOverrideColumns AS required
        WHERE COL_LENGTH(N'dbo.AgencyUserPermissionOverrides', required.ColumnName) IS NULL
    )
BEGIN
    RAISERROR(N'028_AgencyUserPermissionOverrides.sql found an existing dbo.AgencyUserPermissionOverrides table that is missing a required column. The script will not drop or recreate the table.', 16, 1);
    RETURN;
END

IF OBJECT_ID(N'dbo.AgencyUserPermissionOverrides', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.key_constraints
        WHERE name = N'PK_AgencyUserPermissionOverrides'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserPermissionOverrides')
    )
BEGIN
    RAISERROR(N'dbo.AgencyUserPermissionOverrides exists without PK_AgencyUserPermissionOverrides. Review the table before re-running 028_AgencyUserPermissionOverrides.sql.', 16, 1);
    RETURN;
END

IF OBJECT_ID(N'dbo.AgencyUserRoles', N'U') IS NOT NULL
    AND COL_LENGTH(N'dbo.AgencyUserRoles', N'OverrideRevision') IS NULL
BEGIN
    RAISERROR(N'dbo.AgencyUserRoles is missing OverrideRevision. Review the table before re-running 028_AgencyUserPermissionOverrides.sql.', 16, 1);
    RETURN;
END

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.AgencyUserPermissionOverrides')
        AND name = N'PermissionCode'
        AND collation_name IS NOT NULL
        AND collation_name NOT LIKE N'%_CI_%'
)
BEGIN
    RAISERROR(N'PermissionCode is not case-insensitive on dbo.AgencyUserPermissionOverrides. Review the table before re-running 028_AgencyUserPermissionOverrides.sql.', 16, 1);
    RETURN;
END
GO

IF OBJECT_ID(N'dbo.AgencyUserPermissionOverrides', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.foreign_keys
        WHERE name = N'FK_AgencyUserPermissionOverrides_AgencyUserRoles'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserPermissionOverrides')
    )
BEGIN
    ALTER TABLE dbo.AgencyUserPermissionOverrides
        ADD CONSTRAINT FK_AgencyUserPermissionOverrides_AgencyUserRoles FOREIGN KEY (UserId)
            REFERENCES dbo.AgencyUserRoles (UserId)
            ON DELETE NO ACTION
            ON UPDATE NO ACTION;
END
GO

IF OBJECT_ID(N'dbo.AgencyUserPermissionOverrides', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE name = N'CK_AgencyUserPermissionOverrides_PermissionCode_NotBlank'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserPermissionOverrides')
    )
BEGIN
    ALTER TABLE dbo.AgencyUserPermissionOverrides
        ADD CONSTRAINT CK_AgencyUserPermissionOverrides_PermissionCode_NotBlank CHECK (LEN(LTRIM(RTRIM(PermissionCode))) > 0);
END
GO

IF OBJECT_ID(N'dbo.AgencyUserPermissionOverrides', N'U') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1
        FROM sys.default_constraints
        WHERE name = N'DF_AgencyUserPermissionOverrides_CreatedOn'
            AND parent_object_id = OBJECT_ID(N'dbo.AgencyUserPermissionOverrides')
    )
BEGIN
    ALTER TABLE dbo.AgencyUserPermissionOverrides
        ADD CONSTRAINT DF_AgencyUserPermissionOverrides_CreatedOn DEFAULT (GETUTCDATE()) FOR CreatedOn;
END
GO
