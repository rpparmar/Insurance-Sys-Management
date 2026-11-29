-- Idempotent tenant script: reminder log, plus the policy renewal channel switches the dashboard reads.
-- CustomerNotificationLog is one row per customer, policy, channel, occasion, and occasion date.
-- Birthday and anniversary store PolicyId 0. RenewalSmsEnabled and RenewalEmailEnabled default to on.
-- Run on every existing tenant database. Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.PolicyDetails', 'RenewalSmsEnabled') IS NULL
    ALTER TABLE dbo.PolicyDetails
        ADD RenewalSmsEnabled bit NOT NULL
            CONSTRAINT DF_PolicyDetails_RenewalSmsEnabled DEFAULT (1);

IF COL_LENGTH('dbo.PolicyDetails', 'RenewalEmailEnabled') IS NULL
    ALTER TABLE dbo.PolicyDetails
        ADD RenewalEmailEnabled bit NOT NULL
            CONSTRAINT DF_PolicyDetails_RenewalEmailEnabled DEFAULT (1);

IF OBJECT_ID(N'dbo.CustomerNotificationLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerNotificationLog
    (
        CustomerNotificationLogId bigint IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_CustomerNotificationLog PRIMARY KEY,
        CustomerId int NOT NULL,
        PolicyId int NULL,
        Channel nvarchar(16) NOT NULL,
        Occasion nvarchar(32) NOT NULL,
        OccasionDate date NOT NULL,
        SentOnUtc datetime2 NOT NULL,
        Status nvarchar(16) NOT NULL,
        FailureReason nvarchar(200) NULL
    );
END

IF OBJECT_ID(N'dbo.CustomerNotificationLog', N'U') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'UX_CustomerNotificationLog_Customer_Policy_Channel_Occasion_Date'
          AND object_id = OBJECT_ID(N'dbo.CustomerNotificationLog'))
BEGIN
    CREATE UNIQUE INDEX UX_CustomerNotificationLog_Customer_Policy_Channel_Occasion_Date
        ON dbo.CustomerNotificationLog (CustomerId, PolicyId, Channel, Occasion, OccasionDate)
        WHERE PolicyId IS NOT NULL;
END
