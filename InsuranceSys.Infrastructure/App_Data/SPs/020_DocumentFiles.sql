-- Idempotent tenant script: DocumentFiles table and procedures.
-- CustomerDocuments is unused and is not changed.
-- Run on every existing tenant database. Safe to re-run.
-- Do not edit InsureSysManagement_Default.bak.

IF OBJECT_ID(N'dbo.DocumentFiles', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DocumentFiles](
        [DocumentFileID] [int] IDENTITY(1,1) NOT NULL,
        [AgencyID] [int] NOT NULL,
        [CustomerID] [int] NOT NULL,
        [PolicyID] [int] NULL,
        [DocumentTypeCode] [nvarchar](50) NOT NULL,
        [DisplayName] [nvarchar](150) NOT NULL,
        [OriginalFileName] [nvarchar](255) NOT NULL,
        [ObjectKey] [nvarchar](500) NOT NULL,
        [ContentType] [nvarchar](100) NOT NULL,
        [FileExtension] [nvarchar](10) NOT NULL,
        [SizeBytes] [bigint] NOT NULL,
        [Sha256] [char](64) NOT NULL,
        [UploadedByUserId] [int] NOT NULL,
        [UploadedOn] [datetime2](7) NOT NULL CONSTRAINT [DF_DocumentFiles_UploadedOn] DEFAULT (SYSUTCDATETIME()),
        [IsDeleted] [bit] NOT NULL CONSTRAINT [DF_DocumentFiles_IsDeleted] DEFAULT ((0)),
        [DeletedOn] [datetime2](7) NULL,
        [DeletedByUserId] [int] NULL,
        CONSTRAINT [PK_DocumentFiles] PRIMARY KEY CLUSTERED ([DocumentFileID] ASC),
        CONSTRAINT [FK_DocumentFiles_CustomersInfo] FOREIGN KEY ([CustomerID]) REFERENCES [dbo].[CustomersInfo] ([CustomerID]),
        CONSTRAINT [FK_DocumentFiles_PolicyDetails] FOREIGN KEY ([PolicyID]) REFERENCES [dbo].[PolicyDetails] ([PolicyID])
    );
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_DocumentFiles_CustomerID_IsDeleted'
      AND object_id = OBJECT_ID(N'dbo.DocumentFiles')
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_DocumentFiles_CustomerID_IsDeleted]
        ON [dbo].[DocumentFiles] ([CustomerID], [IsDeleted]);
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_DocumentFiles_PolicyID_IsDeleted'
      AND object_id = OBJECT_ID(N'dbo.DocumentFiles')
)
BEGIN
    CREATE NONCLUSTERED INDEX [IX_DocumentFiles_PolicyID_IsDeleted]
        ON [dbo].[DocumentFiles] ([PolicyID], [IsDeleted]);
END
GO

CREATE OR ALTER PROCEDURE [dbo].[DocumentFile_Insert]
    @AgencyID int,
    @CustomerID int,
    @PolicyID int = NULL,
    @DocumentTypeCode nvarchar(50),
    @DisplayName nvarchar(150),
    @OriginalFileName nvarchar(255),
    @ObjectKey nvarchar(500),
    @ContentType nvarchar(100),
    @FileExtension nvarchar(10),
    @SizeBytes bigint,
    @Sha256 char(64),
    @UploadedByUserId int
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.DocumentFiles
    (
        AgencyID,
        CustomerID,
        PolicyID,
        DocumentTypeCode,
        DisplayName,
        OriginalFileName,
        ObjectKey,
        ContentType,
        FileExtension,
        SizeBytes,
        Sha256,
        UploadedByUserId,
        UploadedOn,
        IsDeleted
    )
    VALUES
    (
        @AgencyID,
        @CustomerID,
        @PolicyID,
        @DocumentTypeCode,
        @DisplayName,
        @OriginalFileName,
        @ObjectKey,
        @ContentType,
        @FileExtension,
        @SizeBytes,
        @Sha256,
        @UploadedByUserId,
        SYSUTCDATETIME(),
        0
    );

    SELECT CAST(SCOPE_IDENTITY() AS int) AS DocumentFileID;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[DocumentFile_GetByCustomer]
    @AgencyID int,
    @CustomerID int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        df.DocumentFileID,
        df.AgencyID,
        df.CustomerID,
        df.PolicyID,
        df.DocumentTypeCode,
        df.DisplayName,
        df.OriginalFileName,
        df.ObjectKey,
        df.ContentType,
        df.FileExtension,
        df.SizeBytes,
        df.Sha256,
        df.UploadedByUserId,
        df.UploadedOn,
        pd.PolicyNumber,
        it.InsuranceType
    FROM dbo.DocumentFiles AS df
    INNER JOIN dbo.CustomersInfo AS c
        ON c.CustomerID = df.CustomerID
       AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
    LEFT JOIN dbo.PolicyDetails AS pd
        ON pd.PolicyID = df.PolicyID
       AND pd.CustomerID = df.CustomerID
       AND (pd.IsDeleted = 0 OR pd.IsDeleted IS NULL)
    LEFT JOIN dbo.InsuranceTypeMaster AS it
        ON it.InsuranceTypeId = pd.InsuranceTypeID
    WHERE df.AgencyID = @AgencyID
      AND df.CustomerID = @CustomerID
      AND df.IsDeleted = 0
      AND (df.PolicyID IS NULL OR pd.PolicyID IS NOT NULL)
    ORDER BY df.UploadedOn DESC, df.DocumentFileID DESC;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[DocumentFile_GetByPolicy]
    @AgencyID int,
    @CustomerID int,
    @PolicyID int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        df.DocumentFileID,
        df.AgencyID,
        df.CustomerID,
        df.PolicyID,
        df.DocumentTypeCode,
        df.DisplayName,
        df.OriginalFileName,
        df.ObjectKey,
        df.ContentType,
        df.FileExtension,
        df.SizeBytes,
        df.Sha256,
        df.UploadedByUserId,
        df.UploadedOn,
        pd.PolicyNumber,
        it.InsuranceType
    FROM dbo.DocumentFiles AS df
    INNER JOIN dbo.CustomersInfo AS c
        ON c.CustomerID = df.CustomerID
       AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
    INNER JOIN dbo.PolicyDetails AS pd
        ON pd.PolicyID = df.PolicyID
       AND pd.CustomerID = df.CustomerID
       AND (pd.IsDeleted = 0 OR pd.IsDeleted IS NULL)
    LEFT JOIN dbo.InsuranceTypeMaster AS it
        ON it.InsuranceTypeId = pd.InsuranceTypeID
    WHERE df.AgencyID = @AgencyID
      AND df.CustomerID = @CustomerID
      AND df.PolicyID = @PolicyID
      AND df.IsDeleted = 0
    ORDER BY df.UploadedOn DESC, df.DocumentFileID DESC;
END
GO

CREATE OR ALTER PROCEDURE [dbo].[DocumentFile_GetById]
    @AgencyID int,
    @DocumentFileID int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        df.DocumentFileID,
        df.AgencyID,
        df.CustomerID,
        df.PolicyID,
        df.DocumentTypeCode,
        df.DisplayName,
        df.OriginalFileName,
        df.ObjectKey,
        df.ContentType,
        df.FileExtension,
        df.SizeBytes,
        df.Sha256,
        df.UploadedByUserId,
        df.UploadedOn,
        pd.PolicyNumber,
        it.InsuranceType
    FROM dbo.DocumentFiles AS df
    INNER JOIN dbo.CustomersInfo AS c
        ON c.CustomerID = df.CustomerID
       AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
    LEFT JOIN dbo.PolicyDetails AS pd
        ON pd.PolicyID = df.PolicyID
       AND pd.CustomerID = df.CustomerID
       AND (pd.IsDeleted = 0 OR pd.IsDeleted IS NULL)
    LEFT JOIN dbo.InsuranceTypeMaster AS it
        ON it.InsuranceTypeId = pd.InsuranceTypeID
    WHERE df.AgencyID = @AgencyID
      AND df.DocumentFileID = @DocumentFileID
      AND df.IsDeleted = 0
      AND (df.PolicyID IS NULL OR pd.PolicyID IS NOT NULL);
END
GO

CREATE OR ALTER PROCEDURE [dbo].[DocumentFile_SoftDelete]
    @AgencyID int,
    @DocumentFileID int,
    @DeletedByUserId int
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.DocumentFiles
    SET
        IsDeleted = 1,
        DeletedOn = SYSUTCDATETIME(),
        DeletedByUserId = @DeletedByUserId
    WHERE AgencyID = @AgencyID
      AND DocumentFileID = @DocumentFileID
      AND IsDeleted = 0;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO
