-- Idempotent tenant script: Fire and Burglary risk child tables.
-- One row per policy. Does not add columns to PolicyDetails.
-- Run on every existing tenant database. Safe to re-run.

IF OBJECT_ID(N'dbo.FirePolicyRiskDetails', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[FirePolicyRiskDetails](
        [FirePolicyRiskDetailsId] [int] IDENTITY(1,1) NOT NULL,
        [PolicyId] [int] NOT NULL,
        [PremisesAddress] [nvarchar](500) NOT NULL,
        [PremisesCity] [nvarchar](100) NOT NULL,
        [PremisesPinCode] [varchar](10) NOT NULL,
        [OccupancyType] [varchar](50) NOT NULL,
        [ConstructionClass] [varchar](50) NOT NULL,
        [BuildingAgeYears] [int] NULL,
        [FloorNumber] [varchar](20) NULL,
        [HypothecationBank] [nvarchar](150) NULL,
        [PreviousLossHistory] [bit] NOT NULL CONSTRAINT [DF_FirePolicyRiskDetails_PreviousLossHistory] DEFAULT ((0)),
        [PreviousLossDetails] [nvarchar](500) NULL,
        [DeductibleAmount] [decimal](18, 2) NOT NULL,
        [BasisOfValuation] [varchar](30) NOT NULL,
        [BuildingSumInsured] [decimal](18, 2) NULL,
        [PlantMachinerySumInsured] [decimal](18, 2) NULL,
        [StockSumInsured] [decimal](18, 2) NULL,
        [FurnitureFixturesSumInsured] [decimal](18, 2) NULL,
        [HasHazardousGoods] [bit] NOT NULL CONSTRAINT [DF_FirePolicyRiskDetails_HasHazardousGoods] DEFAULT ((0)),
        [HazardousGoodsDescription] [nvarchar](300) NULL,
        [FireProtectionMeasures] [nvarchar](250) NULL,
        [HasValidFireNOC] [bit] NOT NULL CONSTRAINT [DF_FirePolicyRiskDetails_HasValidFireNOC] DEFAULT ((0)),
        [DistanceToFireStationKm] [decimal](5, 2) NULL,
        [IsFloaterPolicy] [bit] NOT NULL CONSTRAINT [DF_FirePolicyRiskDetails_IsFloaterPolicy] DEFAULT ((0)),
        [IncludeSTFI] [bit] NOT NULL CONSTRAINT [DF_FirePolicyRiskDetails_IncludeSTFI] DEFAULT ((0)),
        [IncludeEarthquake] [bit] NOT NULL CONSTRAINT [DF_FirePolicyRiskDetails_IncludeEarthquake] DEFAULT ((0)),
        [IncludeTerrorism] [bit] NOT NULL CONSTRAINT [DF_FirePolicyRiskDetails_IncludeTerrorism] DEFAULT ((0)),
        [CreatedOn] [datetime2](7) NULL,
        [UpdatedOn] [datetime2](7) NULL,
        CONSTRAINT [PK_FirePolicyRiskDetails] PRIMARY KEY CLUSTERED ([FirePolicyRiskDetailsId] ASC)
    );

    CREATE UNIQUE NONCLUSTERED INDEX [IX_FirePolicyRiskDetails_PolicyId]
        ON [dbo].[FirePolicyRiskDetails]([PolicyId] ASC);

    ALTER TABLE [dbo].[FirePolicyRiskDetails] WITH CHECK
        ADD CONSTRAINT [FK_FirePolicyRiskDetails_PolicyDetails_PolicyId] FOREIGN KEY([PolicyId])
        REFERENCES [dbo].[PolicyDetails] ([PolicyID]);

    ALTER TABLE [dbo].[FirePolicyRiskDetails] CHECK CONSTRAINT [FK_FirePolicyRiskDetails_PolicyDetails_PolicyId];
END
GO

IF OBJECT_ID(N'dbo.BurglaryPolicyRiskDetails', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[BurglaryPolicyRiskDetails](
        [BurglaryPolicyRiskDetailsId] [int] IDENTITY(1,1) NOT NULL,
        [PolicyId] [int] NOT NULL,
        [PremisesAddress] [nvarchar](500) NOT NULL,
        [PremisesCity] [nvarchar](100) NOT NULL,
        [PremisesPinCode] [varchar](10) NOT NULL,
        [OccupancyType] [varchar](50) NOT NULL,
        [ConstructionClass] [varchar](50) NOT NULL,
        [BuildingAgeYears] [int] NULL,
        [FloorNumber] [varchar](20) NULL,
        [HypothecationBank] [nvarchar](150) NULL,
        [PreviousLossHistory] [bit] NOT NULL CONSTRAINT [DF_BurglaryPolicyRiskDetails_PreviousLossHistory] DEFAULT ((0)),
        [PreviousLossDetails] [nvarchar](500) NULL,
        [DeductibleAmount] [decimal](18, 2) NOT NULL,
        [CoverageBasis] [varchar](30) NOT NULL,
        [FirstLossPercentage] [decimal](5, 2) NULL,
        [StockInTradeSumInsured] [decimal](18, 2) NULL,
        [CashInSafeSumInsured] [decimal](18, 2) NULL,
        [CashInTransitSumInsured] [decimal](18, 2) NULL,
        [PhysicalSecurityMeasures] [nvarchar](250) NOT NULL,
        [ElectronicSecuritySystems] [nvarchar](250) NULL,
        [Has24x7SecurityGuard] [bit] NOT NULL CONSTRAINT [DF_BurglaryPolicyRiskDetails_Has24x7SecurityGuard] DEFAULT ((0)),
        [SafeMakeAndModel] [nvarchar](100) NULL,
        [MaxUnoccupancyDays] [int] NOT NULL,
        [IncludeTheftExtension] [bit] NOT NULL CONSTRAINT [DF_BurglaryPolicyRiskDetails_IncludeTheftExtension] DEFAULT ((0)),
        [IncludeRSMD] [bit] NOT NULL CONSTRAINT [DF_BurglaryPolicyRiskDetails_IncludeRSMD] DEFAULT ((0)),
        [CreatedOn] [datetime2](7) NULL,
        [UpdatedOn] [datetime2](7) NULL,
        CONSTRAINT [PK_BurglaryPolicyRiskDetails] PRIMARY KEY CLUSTERED ([BurglaryPolicyRiskDetailsId] ASC)
    );

    CREATE UNIQUE NONCLUSTERED INDEX [IX_BurglaryPolicyRiskDetails_PolicyId]
        ON [dbo].[BurglaryPolicyRiskDetails]([PolicyId] ASC);

    ALTER TABLE [dbo].[BurglaryPolicyRiskDetails] WITH CHECK
        ADD CONSTRAINT [FK_BurglaryPolicyRiskDetails_PolicyDetails_PolicyId] FOREIGN KEY([PolicyId])
        REFERENCES [dbo].[PolicyDetails] ([PolicyID]);

    ALTER TABLE [dbo].[BurglaryPolicyRiskDetails] CHECK CONSTRAINT [FK_BurglaryPolicyRiskDetails_PolicyDetails_PolicyId];
END
GO
