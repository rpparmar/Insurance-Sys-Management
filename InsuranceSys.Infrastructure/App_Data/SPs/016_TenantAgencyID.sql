-- Adds nullable AgencyID on mapped tenant tables when the column is absent.
-- No index. No foreign key. Safe to re-run.
-- 001_TenentDB_Schema.sql already declares these columns for a new database.
-- CustomerDocuments and NomineeMaster are not mapped and are not changed here.

IF COL_LENGTH('dbo.CompanyMaster', 'AgencyID') IS NULL
    ALTER TABLE dbo.CompanyMaster ADD AgencyID int NULL;

IF COL_LENGTH('dbo.CustomersInfo', 'AgencyID') IS NULL
    ALTER TABLE dbo.CustomersInfo ADD AgencyID int NULL;

IF COL_LENGTH('dbo.InsuranceTypeMaster', 'AgencyID') IS NULL
    ALTER TABLE dbo.InsuranceTypeMaster ADD AgencyID int NULL;

IF COL_LENGTH('dbo.LeadManagement', 'AgencyID') IS NULL
    ALTER TABLE dbo.LeadManagement ADD AgencyID int NULL;

IF COL_LENGTH('dbo.LeadStatus', 'AgencyID') IS NULL
    ALTER TABLE dbo.LeadStatus ADD AgencyID int NULL;

IF COL_LENGTH('dbo.Mapping_Company_InsuranceType', 'AgencyID') IS NULL
    ALTER TABLE dbo.Mapping_Company_InsuranceType ADD AgencyID int NULL;

IF COL_LENGTH('dbo.PolicyDetails', 'AgencyID') IS NULL
    ALTER TABLE dbo.PolicyDetails ADD AgencyID int NULL;

IF COL_LENGTH('dbo.PolicyPayment', 'AgencyID') IS NULL
    ALTER TABLE dbo.PolicyPayment ADD AgencyID int NULL;

IF COL_LENGTH('dbo.VehicleDetails', 'AgencyID') IS NULL
    ALTER TABLE dbo.VehicleDetails ADD AgencyID int NULL;
