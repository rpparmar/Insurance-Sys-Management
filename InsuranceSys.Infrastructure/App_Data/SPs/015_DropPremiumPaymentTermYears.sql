-- Drops PremiumPaymentTermYears from PolicyDetails when the column is still present.
-- 009_PolicyDetails_PolicyTermYears.sql is the historical add script and is unchanged.
-- Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.PolicyDetails', 'PremiumPaymentTermYears') IS NOT NULL
    ALTER TABLE dbo.PolicyDetails DROP COLUMN PremiumPaymentTermYears;
