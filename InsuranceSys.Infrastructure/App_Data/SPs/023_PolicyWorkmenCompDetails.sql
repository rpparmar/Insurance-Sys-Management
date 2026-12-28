-- Idempotent tenant script: Workmen's Compensation child table.
-- One row per policy. Does not add columns to PolicyDetails. No TenantId: the tenant database is the isolation boundary.
-- Run on every existing tenant database. Safe to re-run.
-- Column layout matches 001_TenentDB_Schema.sql. This update script is not a copy of that baseline.

IF OBJECT_ID(N'dbo.PolicyWorkmenCompDetails', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PolicyWorkmenCompDetails
    (
        PolicyWorkmenCompDetailsId int IDENTITY(1,1) NOT NULL,
        PolicyId int NOT NULL,
        BusinessNature nvarchar(150) NOT NULL,
        WorkSiteAddress nvarchar(500) NOT NULL,
        PolicyBasis varchar(30) NOT NULL,
        SkilledWorkerCount int NOT NULL,
        SkilledAnnualWages decimal(18, 2) NOT NULL,
        UnskilledWorkerCount int NOT NULL,
        UnskilledAnnualWages decimal(18, 2) NOT NULL,
        ClericalStaffCount int NULL,
        ClericalAnnualWages decimal(18, 2) NULL,
        IncludesContractWorkers bit NOT NULL,
        ContractorName nvarchar(200) NULL,
        MedicalExtensionLimit decimal(18, 2) NULL,
        IncludeOccupationalDisease bit NOT NULL,
        IncludeCompressedAirTerrorism bit NOT NULL,
        CreatedOn datetime2(7) NULL,
        UpdatedOn datetime2(7) NULL,
        CONSTRAINT PK_PolicyWorkmenCompDetails PRIMARY KEY CLUSTERED (PolicyWorkmenCompDetailsId ASC)
    );

    ALTER TABLE dbo.PolicyWorkmenCompDetails
        ADD CONSTRAINT DF_PolicyWorkmenCompDetails_IncludesContractWorkers DEFAULT ((0)) FOR IncludesContractWorkers;
    ALTER TABLE dbo.PolicyWorkmenCompDetails
        ADD CONSTRAINT DF_PolicyWorkmenCompDetails_IncludeOccupationalDisease DEFAULT ((0)) FOR IncludeOccupationalDisease;
    ALTER TABLE dbo.PolicyWorkmenCompDetails
        ADD CONSTRAINT DF_PolicyWorkmenCompDetails_IncludeCompressedAirTerrorism DEFAULT ((0)) FOR IncludeCompressedAirTerrorism;

    CREATE UNIQUE NONCLUSTERED INDEX IX_PolicyWorkmenCompDetails_PolicyId
        ON dbo.PolicyWorkmenCompDetails (PolicyId ASC);

    ALTER TABLE dbo.PolicyWorkmenCompDetails WITH CHECK
        ADD CONSTRAINT FK_PolicyWorkmenCompDetails_PolicyDetails_PolicyId FOREIGN KEY (PolicyId)
        REFERENCES dbo.PolicyDetails (PolicyID);

    ALTER TABLE dbo.PolicyWorkmenCompDetails
        CHECK CONSTRAINT FK_PolicyWorkmenCompDetails_PolicyDetails_PolicyId;
END
GO
