-- Idempotent tenant script: optional policy term columns on PolicyDetails.
-- Nullable int. Does not add columns to product-specific tables.
-- Run on every existing tenant database. Safe to re-run.

IF COL_LENGTH('dbo.PolicyDetails', 'PolicyTermYears') IS NULL
    ALTER TABLE dbo.PolicyDetails
        ADD PolicyTermYears int NULL;

IF COL_LENGTH('dbo.PolicyDetails', 'PremiumPaymentTermYears') IS NULL
    ALTER TABLE dbo.PolicyDetails
        ADD PremiumPaymentTermYears int NULL;
