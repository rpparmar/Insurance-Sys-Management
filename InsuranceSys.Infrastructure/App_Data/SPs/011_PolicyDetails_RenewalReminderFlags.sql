-- Idempotent tenant script: policy-level renewal reminder switches on PolicyDetails.
-- bit NOT NULL, default 1, so a policy saved before these columns existed reopens with both switches on.
-- Does not add columns to product-specific tables or to the master database.
-- Run on every existing tenant database. Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.PolicyDetails', 'RenewalSmsEnabled') IS NULL
    ALTER TABLE dbo.PolicyDetails
        ADD RenewalSmsEnabled bit NOT NULL
            CONSTRAINT DF_PolicyDetails_RenewalSmsEnabled DEFAULT (1);

IF COL_LENGTH('dbo.PolicyDetails', 'RenewalEmailEnabled') IS NULL
    ALTER TABLE dbo.PolicyDetails
        ADD RenewalEmailEnabled bit NOT NULL
            CONSTRAINT DF_PolicyDetails_RenewalEmailEnabled DEFAULT (1);
