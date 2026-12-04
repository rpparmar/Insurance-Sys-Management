-- Idempotent tenant script: creator id on customers and leads.
-- Nullable int. Not a foreign key to AgencyUsers. Existing rows stay null.
-- Run on every existing tenant database. Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.CustomersInfo', 'UserId') IS NULL
    ALTER TABLE dbo.CustomersInfo
        ADD UserId int NULL;

IF COL_LENGTH('dbo.LeadManagement', 'UserId') IS NULL
    ALTER TABLE dbo.LeadManagement
        ADD UserId int NULL;

IF COL_LENGTH('dbo.CustomersInfo', 'UserId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_CustomersInfo_UserId'
          AND object_id = OBJECT_ID(N'dbo.CustomersInfo'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_CustomersInfo_UserId
        ON dbo.CustomersInfo (UserId);
END

IF COL_LENGTH('dbo.LeadManagement', 'UserId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_LeadManagement_UserId'
          AND object_id = OBJECT_ID(N'dbo.LeadManagement'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_LeadManagement_UserId
        ON dbo.LeadManagement (UserId);
END
