-- Idempotent tenant script: inserter id on customers and leads.
-- Nullable int. Not a foreign key to AgencyUsers. Existing rows stay null. No backfill.
-- Run on every existing tenant database. Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.CustomersInfo', 'CreatedByUserId') IS NULL
    ALTER TABLE dbo.CustomersInfo
        ADD CreatedByUserId int NULL;

IF COL_LENGTH('dbo.LeadManagement', 'CreatedByUserId') IS NULL
    ALTER TABLE dbo.LeadManagement
        ADD CreatedByUserId int NULL;

IF COL_LENGTH('dbo.CustomersInfo', 'CreatedByUserId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_CustomersInfo_CreatedByUserId'
          AND object_id = OBJECT_ID(N'dbo.CustomersInfo'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_CustomersInfo_CreatedByUserId
        ON dbo.CustomersInfo (CreatedByUserId);
END

IF COL_LENGTH('dbo.LeadManagement', 'CreatedByUserId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_LeadManagement_CreatedByUserId'
          AND object_id = OBJECT_ID(N'dbo.LeadManagement'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_LeadManagement_CreatedByUserId
        ON dbo.LeadManagement (CreatedByUserId);
END
