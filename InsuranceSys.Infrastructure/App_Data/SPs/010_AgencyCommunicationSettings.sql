-- Idempotent tenant script: one agency email gateway row.
-- SMS columns are kept for a later screen. They are nullable and defaulted,
-- so saving email settings does not require an SMS value.
-- Password and API key columns store ciphertext only.
-- Run on every existing tenant database. Safe to re-run.

IF OBJECT_ID(N'dbo.AgencyCommunicationSettings', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AgencyCommunicationSettings](
        [AgencyCommunicationSettingsId] [int] IDENTITY(1,1) NOT NULL,
        [SmtpHost] [nvarchar](255) NOT NULL CONSTRAINT [DF_AgencyCommunicationSettings_SmtpHost] DEFAULT (N''),
        [SmtpPort] [int] NULL,
        [UserName] [nvarchar](256) NOT NULL CONSTRAINT [DF_AgencyCommunicationSettings_UserName] DEFAULT (N''),
        [SmtpPassword] [nvarchar](max) NOT NULL CONSTRAINT [DF_AgencyCommunicationSettings_SmtpPassword] DEFAULT (N''),
        [ConnectionTimeoutSeconds] [int] NULL,
        [Domain] [nvarchar](255) NOT NULL CONSTRAINT [DF_AgencyCommunicationSettings_Domain] DEFAULT (N''),
        [UseSsl] [bit] NOT NULL CONSTRAINT [DF_AgencyCommunicationSettings_UseSsl] DEFAULT ((0)),
        [SendAsAddress] [nvarchar](256) NOT NULL CONSTRAINT [DF_AgencyCommunicationSettings_SendAsAddress] DEFAULT (N''),
        [ReportingEmailAddress] [nvarchar](500) NOT NULL CONSTRAINT [DF_AgencyCommunicationSettings_ReportingEmailAddress] DEFAULT (N''),
        [SmsEnabled] [bit] NULL CONSTRAINT [DF_AgencyCommunicationSettings_SmsEnabled] DEFAULT ((0)),
        [SmsGatewayUrl] [nvarchar](500) NULL CONSTRAINT [DF_AgencyCommunicationSettings_SmsGatewayUrl] DEFAULT (N''),
        [SmsSenderId] [nvarchar](64) NULL CONSTRAINT [DF_AgencyCommunicationSettings_SmsSenderId] DEFAULT (N''),
        [SmsApiKeyProtected] [nvarchar](max) NULL CONSTRAINT [DF_AgencyCommunicationSettings_SmsApiKeyProtected] DEFAULT (N''),
        [CreatedOn] [datetime2](7) NULL,
        [UpdatedOn] [datetime2](7) NULL,
        CONSTRAINT [PK_AgencyCommunicationSettings] PRIMARY KEY CLUSTERED ([AgencyCommunicationSettingsId] ASC)
    );
END
GO

-- Existing tables keep the SMS columns and stop requiring them on an email save.
IF OBJECT_ID(N'dbo.AgencyCommunicationSettings', N'U') IS NOT NULL
BEGIN
    IF COLUMNPROPERTY(OBJECT_ID(N'dbo.AgencyCommunicationSettings'), N'SmsEnabled', 'AllowsNull') = 0
        ALTER TABLE [dbo].[AgencyCommunicationSettings] ALTER COLUMN [SmsEnabled] [bit] NULL;

    IF COLUMNPROPERTY(OBJECT_ID(N'dbo.AgencyCommunicationSettings'), N'SmsGatewayUrl', 'AllowsNull') = 0
        ALTER TABLE [dbo].[AgencyCommunicationSettings] ALTER COLUMN [SmsGatewayUrl] [nvarchar](500) NULL;

    IF COLUMNPROPERTY(OBJECT_ID(N'dbo.AgencyCommunicationSettings'), N'SmsSenderId', 'AllowsNull') = 0
        ALTER TABLE [dbo].[AgencyCommunicationSettings] ALTER COLUMN [SmsSenderId] [nvarchar](64) NULL;

    IF COLUMNPROPERTY(OBJECT_ID(N'dbo.AgencyCommunicationSettings'), N'SmsApiKeyProtected', 'AllowsNull') = 0
        ALTER TABLE [dbo].[AgencyCommunicationSettings] ALTER COLUMN [SmsApiKeyProtected] [nvarchar](max) NULL;
END
GO
