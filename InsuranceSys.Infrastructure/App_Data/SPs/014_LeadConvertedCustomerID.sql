-- Idempotent tenant script: customer created from a lead.
-- Adds nullable int ConvertedCustomerID on dbo.LeadManagement when the column is absent,
-- then a nonclustered index, then the updated Lead_GetAll procedure (CREATE and ALTER).
-- This file does not replace 014_CustomerAndLead_AssignedTo.sql.
-- Run on every existing tenant database. Safe to re-run. Do not edit InsureSysManagement_Default.bak.

IF COL_LENGTH('dbo.LeadManagement', 'ConvertedCustomerID') IS NULL
    ALTER TABLE dbo.LeadManagement
        ADD ConvertedCustomerID int NULL;

IF COL_LENGTH('dbo.LeadManagement', 'ConvertedCustomerID') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE name = N'IX_LeadManagement_ConvertedCustomerID'
          AND object_id = OBJECT_ID(N'dbo.LeadManagement'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_LeadManagement_ConvertedCustomerID
        ON dbo.LeadManagement (ConvertedCustomerID);
END

if object_ID('[dbo].[Lead_GetAll]') is  null
begin
exec('
CREATE PROCEDURE [dbo].[Lead_GetAll]  
 @PageNumber INT,
	@PageSize INT,
	@SearchTerm varchar(100)='''',
	@SortExp varchar(50)=''1 ASC''
AS  
BEGIN  
 SET NOCOUNT ON;  
   
 DECLARE @sql NVARCHAR(MAX);  
 DECLARE @params NVARCHAR(MAX)=N''@PageNumber INT,@PageSize INT,@SearchTerm VARCHAR(50),@SortExp VARCHAR(50)'';  
  
SELECT COUNT(*) AS TotalRecords FROM LeadManagement WHERE ISNULL(IsDeleted,0)<>1 
	AND 
	(
		''''+CONVERT(VARCHAR(50), @SearchTerm)+'''' IS NULL OR FirstName LIKE ''%''+CONVERT(VARCHAR(50), @SearchTerm)+''%''
	)

 SET @sql=N''  
  SELECT 
		[LeadID]
		,[FirstName]
		,[LastName]
		,[Email]
		,[PhoneNumber]
		,LeadStatus.[LeadStatus]
		,[LeadSource]
		,[AssignedTo]
		,[InquiryDate]
		,[NextFollowUpDate]
		,[Notes]
		,[Address]
		,Comp.[CompanyName] AS CompanyName
		,PolicyType.[InsuranceType]  AS PolicyType
		,Lead.[ConvertedCustomerID]
		,(SELECT TOP 1 Cust.[EncryptedCustomerId]
			FROM CustomersInfo Cust
			WHERE Cust.LeadID = Lead.LeadID AND ISNULL(Cust.IsDeleted,0)<>1
			ORDER BY Cust.CustomerID) AS EncryptedCustomerId
		FROM LeadManagement Lead
		LEFT JOIN CompanyMaster Comp ON Lead.CompanyID=Comp.CompanyID
		LEFT JOIN InsuranceTypeMaster PolicyType ON PolicyType.InsuranceTypeId=Lead.PolicyTypeID
		LEFT JOIN LeadStatus ON LeadStatus.LeadStatusID=Lead.LeadStatus
		WHERE 
			ISNULL(Lead.IsDeleted,0)<>1 
			AND 
			(
				''''''+CONVERT(VARCHAR(50), @SearchTerm)+'''''' IS NULL OR FirstName LIKE ''''%''''+CONVERT(VARCHAR(50), @SearchTerm)+''''%''''
			)
			ORDER BY '' + CONVERT(VARCHAR(50), @sortexp) + ''  
			OFFSET '' + CONVERT(VARCHAR(10), @PageNumber) + '' ROWS FETCH NEXT '' + CONVERT(VARCHAR(10), @PageSize) + '' ROWS ONLY;   
 ''  
   
 EXEC sp_executesql   
	@sql  
	,@params  
	,@PageNumber=@PageNumber  
	,@PageSize=@PageSize  
	,@SearchTerm=@SearchTerm  
	,@SortExp=@SortExp  
   
END    
')
END
Else
begin
exec('
ALTER PROCEDURE [dbo].[Lead_GetAll]  
 @PageNumber INT,
	@PageSize INT,
	@SearchTerm varchar(100)='''',
	@SortExp varchar(50)=''1 ASC''
AS  
BEGIN  
 SET NOCOUNT ON;  
   
 DECLARE @sql NVARCHAR(MAX);  
 DECLARE @params NVARCHAR(MAX)=N''@PageNumber INT,@PageSize INT,@SearchTerm VARCHAR(50),@SortExp VARCHAR(50)'';  
  
SELECT COUNT(*) AS TotalRecords FROM LeadManagement WHERE ISNULL(IsDeleted,0)<>1 
	AND 
	(
		''''+CONVERT(VARCHAR(50), @SearchTerm)+'''' IS NULL OR FirstName LIKE ''%''+CONVERT(VARCHAR(50), @SearchTerm)+''%''
	)

 SET @sql=N''  
  SELECT 
		[LeadID]
		,[FirstName]
		,[LastName]
		,[Email]
		,[PhoneNumber]
		,LeadStatus.[LeadStatus]
		,[LeadSource]
		,[AssignedTo]
		,[InquiryDate]
		,[NextFollowUpDate]
		,[Notes]
		,[Address]
		,Comp.[CompanyName] AS CompanyName
		,PolicyType.[InsuranceType]  AS PolicyType
		,Lead.[ConvertedCustomerID]
		,(SELECT TOP 1 Cust.[EncryptedCustomerId]
			FROM CustomersInfo Cust
			WHERE Cust.LeadID = Lead.LeadID AND ISNULL(Cust.IsDeleted,0)<>1
			ORDER BY Cust.CustomerID) AS EncryptedCustomerId
		FROM LeadManagement Lead
		LEFT JOIN CompanyMaster Comp ON Lead.CompanyID=Comp.CompanyID
		LEFT JOIN InsuranceTypeMaster PolicyType ON PolicyType.InsuranceTypeId=Lead.PolicyTypeID
		LEFT JOIN LeadStatus ON LeadStatus.LeadStatusID=Lead.LeadStatus
		WHERE 
			ISNULL(Lead.IsDeleted,0)<>1 
			AND 
			(
				''''''+CONVERT(VARCHAR(50), @SearchTerm)+'''''' IS NULL OR FirstName LIKE ''''%''''+CONVERT(VARCHAR(50), @SearchTerm)+''''%''''
			)
			ORDER BY '' + CONVERT(VARCHAR(50), @sortexp) + ''  
			OFFSET '' + CONVERT(VARCHAR(10), @PageNumber) + '' ROWS FETCH NEXT '' + CONVERT(VARCHAR(10), @PageSize) + '' ROWS ONLY;   
 ''  
   
 EXEC sp_executesql   
	@sql  
	,@params  
	,@PageNumber=@PageNumber  
	,@PageSize=@PageSize  
	,@SearchTerm=@SearchTerm  
	,@SortExp=@SortExp  
   
END  
')end