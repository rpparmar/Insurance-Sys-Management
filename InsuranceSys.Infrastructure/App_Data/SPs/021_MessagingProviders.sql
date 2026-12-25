-- Idempotent tenant script: provider-agnostic SMS and WhatsApp, templates, and reminder log columns.
-- Existing SMS gateway rows read as provider generic and keep working.
-- WhatsApp is opt-in on the customer. Run on every existing tenant database. Safe to re-run.
-- Do not edit InsureSysManagement_Default.bak.

IF OBJECT_ID(N'dbo.AgencyCommunicationSettings', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.AgencyCommunicationSettings', 'SmsProviderKey') IS NULL
        ALTER TABLE dbo.AgencyCommunicationSettings
            ADD SmsProviderKey nvarchar(32) NOT NULL
                CONSTRAINT DF_AgencyCommunicationSettings_SmsProviderKey DEFAULT (N'generic');

    IF COL_LENGTH('dbo.AgencyCommunicationSettings', 'SmsProviderConfigProtected') IS NULL
        ALTER TABLE dbo.AgencyCommunicationSettings
            ADD SmsProviderConfigProtected nvarchar(max) NULL;

    IF COL_LENGTH('dbo.AgencyCommunicationSettings', 'WhatsAppEnabled') IS NULL
        ALTER TABLE dbo.AgencyCommunicationSettings
            ADD WhatsAppEnabled bit NOT NULL
                CONSTRAINT DF_AgencyCommunicationSettings_WhatsAppEnabled DEFAULT (0);

    IF COL_LENGTH('dbo.AgencyCommunicationSettings', 'WhatsAppProviderKey') IS NULL
        ALTER TABLE dbo.AgencyCommunicationSettings
            ADD WhatsAppProviderKey nvarchar(32) NULL;

    IF COL_LENGTH('dbo.AgencyCommunicationSettings', 'WhatsAppSenderId') IS NULL
        ALTER TABLE dbo.AgencyCommunicationSettings
            ADD WhatsAppSenderId nvarchar(64) NULL;

    IF COL_LENGTH('dbo.AgencyCommunicationSettings', 'WhatsAppProviderConfigProtected') IS NULL
        ALTER TABLE dbo.AgencyCommunicationSettings
            ADD WhatsAppProviderConfigProtected nvarchar(max) NULL;

    IF COL_LENGTH('dbo.AgencyCommunicationSettings', 'AutoSendEnabled') IS NULL
        ALTER TABLE dbo.AgencyCommunicationSettings
            ADD AutoSendEnabled bit NOT NULL
                CONSTRAINT DF_AgencyCommunicationSettings_AutoSendEnabled DEFAULT (0);
END
GO

IF OBJECT_ID(N'dbo.AgencyMessageTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AgencyMessageTemplates
    (
        AgencyMessageTemplateId int IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_AgencyMessageTemplates PRIMARY KEY,
        Channel nvarchar(16) NOT NULL,
        Occasion nvarchar(32) NOT NULL,
        ProviderTemplateId nvarchar(100) NOT NULL,
        BodyText nvarchar(1000) NOT NULL,
        VariableOrder nvarchar(200) NOT NULL,
        IsActive bit NOT NULL
            CONSTRAINT DF_AgencyMessageTemplates_IsActive DEFAULT (1),
        CreatedOn datetime2 NULL,
        UpdatedOn datetime2 NULL
    );
END
GO

IF OBJECT_ID(N'dbo.AgencyMessageTemplates', N'U') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'UX_AgencyMessageTemplates_Channel_Occasion_Active'
          AND object_id = OBJECT_ID(N'dbo.AgencyMessageTemplates'))
BEGIN
    CREATE UNIQUE INDEX UX_AgencyMessageTemplates_Channel_Occasion_Active
        ON dbo.AgencyMessageTemplates (Channel, Occasion)
        WHERE IsActive = 1;
END
GO

IF COL_LENGTH('dbo.CustomersInfo', 'WhatsAppReminderEnabled') IS NULL
    ALTER TABLE dbo.CustomersInfo
        ADD WhatsAppReminderEnabled bit NOT NULL
            CONSTRAINT DF_CustomersInfo_WhatsAppReminderEnabled DEFAULT (0);
GO

IF COL_LENGTH('dbo.PolicyDetails', 'RenewalWhatsAppEnabled') IS NULL
    ALTER TABLE dbo.PolicyDetails
        ADD RenewalWhatsAppEnabled bit NOT NULL
            CONSTRAINT DF_PolicyDetails_RenewalWhatsAppEnabled DEFAULT (1);
GO

IF OBJECT_ID(N'dbo.CustomerNotificationLog', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.CustomerNotificationLog', 'ProviderKey') IS NULL
        ALTER TABLE dbo.CustomerNotificationLog ADD ProviderKey nvarchar(32) NULL;

    IF COL_LENGTH('dbo.CustomerNotificationLog', 'ProviderMessageId') IS NULL
        ALTER TABLE dbo.CustomerNotificationLog ADD ProviderMessageId nvarchar(100) NULL;

    IF COL_LENGTH('dbo.CustomerNotificationLog', 'AttemptCount') IS NULL
        ALTER TABLE dbo.CustomerNotificationLog
            ADD AttemptCount int NOT NULL
                CONSTRAINT DF_CustomerNotificationLog_AttemptCount DEFAULT (1);

    IF COL_LENGTH('dbo.CustomerNotificationLog', 'IsRetryable') IS NULL
        ALTER TABLE dbo.CustomerNotificationLog
            ADD IsRetryable bit NOT NULL
                CONSTRAINT DF_CustomerNotificationLog_IsRetryable DEFAULT (0);
END
GO
