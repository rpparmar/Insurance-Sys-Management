-- Idempotent tenant script.
-- CustomersInfo.UserId is renamed to AssignedTo. Existing values stay.
-- LeadManagement.UserId is copied onto AssignedTo, then the column and its index are dropped.
-- CreatedByUserId is unchanged. No foreign key. Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.CustomersInfo', 'UserId') IS NOT NULL
   AND COL_LENGTH('dbo.CustomersInfo', 'AssignedTo') IS NULL
    EXEC sp_rename N'dbo.CustomersInfo.UserId', N'AssignedTo', N'COLUMN';

IF EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_CustomersInfo_UserId'
          AND object_id = OBJECT_ID(N'dbo.CustomersInfo'))
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_CustomersInfo_AssignedTo'
          AND object_id = OBJECT_ID(N'dbo.CustomersInfo'))
    EXEC sp_rename N'dbo.CustomersInfo.IX_CustomersInfo_UserId', N'IX_CustomersInfo_AssignedTo', N'INDEX';

IF COL_LENGTH('dbo.LeadManagement', 'UserId') IS NOT NULL
   AND COL_LENGTH('dbo.LeadManagement', 'AssignedTo') IS NOT NULL
    UPDATE dbo.LeadManagement
    SET AssignedTo = UserId;

IF EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_LeadManagement_UserId'
          AND object_id = OBJECT_ID(N'dbo.LeadManagement'))
    DROP INDEX IX_LeadManagement_UserId ON dbo.LeadManagement;

IF COL_LENGTH('dbo.LeadManagement', 'UserId') IS NOT NULL
    ALTER TABLE dbo.LeadManagement DROP COLUMN UserId;

IF COL_LENGTH('dbo.LeadManagement', 'AssignedTo') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_LeadManagement_AssignedTo'
          AND object_id = OBJECT_ID(N'dbo.LeadManagement'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_LeadManagement_AssignedTo
        ON dbo.LeadManagement (AssignedTo);
END
