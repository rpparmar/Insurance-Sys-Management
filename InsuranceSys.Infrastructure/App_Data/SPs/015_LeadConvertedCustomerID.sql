-- Idempotent tenant script: customer created from a lead.
-- Nullable int ConvertedCustomerID. Not a foreign key. Existing rows stay null. No backfill.
-- Run on every existing tenant database, then run Lead_GetAll.sql again.
-- 014_CustomerAndLead_AssignedTo.sql is unchanged. Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.LeadManagement', 'ConvertedCustomerID') IS NULL
    ALTER TABLE dbo.LeadManagement
        ADD ConvertedCustomerID int NULL;

IF COL_LENGTH('dbo.LeadManagement', 'ConvertedCustomerID') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_LeadManagement_ConvertedCustomerID'
          AND object_id = OBJECT_ID(N'dbo.LeadManagement'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_LeadManagement_ConvertedCustomerID
        ON dbo.LeadManagement (ConvertedCustomerID);
END
