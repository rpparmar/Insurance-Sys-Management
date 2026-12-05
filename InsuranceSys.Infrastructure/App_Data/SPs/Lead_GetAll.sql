if object_ID('[dbo].[Lead_GetAll]') is  null
begin
exec('
CREATE PROCEDURE [dbo].[Lead_GetAll]  
 @PageNumber INT,
	@PageSize INT,
	@SearchTerm varchar(100)='''',
	@SortExp varchar(50)=''1 ASC'',
	@LeadListMode varchar(10)=''0''
AS  
BEGIN  
 SET NOCOUNT ON;  
   
 DECLARE @sql NVARCHAR(MAX);  
 DECLARE @params NVARCHAR(MAX)=N''@PageNumber INT,@PageSize INT,@SearchTerm VARCHAR(50),@SortExp VARCHAR(50),@LeadListMode VARCHAR(10)'';  
  
SELECT COUNT(*) AS TotalRecords FROM LeadManagement WHERE ISNULL(IsDeleted,0)<>1 
	AND 
	(
		''''+CONVERT(VARCHAR(50), @SearchTerm)+'''' IS NULL OR FirstName LIKE ''%''+CONVERT(VARCHAR(50), @SearchTerm)+''%''
	)
	AND (
		(@LeadListMode = ''1'' AND ConvertedCustomerID IS NOT NULL)
		OR (@LeadListMode <> ''1'' AND ConvertedCustomerID IS NULL)
	)

 SET @sql=N''  
  SELECT 
		[LeadID]
		,[FirstName]
		,[LastName]
		,[PhoneNumber]
		,LeadStatus.[LeadStatus]
		,[AssignedTo]
		,[InquiryDate]
		,[NextFollowUpDate]
		,[Notes]
		,[Address]
		,PolicyType.[InsuranceType]  AS PolicyType
		,Lead.[ConvertedCustomerID]
		,(SELECT TOP 1 Cust.[EncryptedCustomerId]
			FROM CustomersInfo Cust
			WHERE Cust.LeadID = Lead.LeadID AND ISNULL(Cust.IsDeleted,0)<>1
			ORDER BY Cust.CustomerID) AS EncryptedCustomerId
		FROM LeadManagement Lead
		LEFT JOIN InsuranceTypeMaster PolicyType ON PolicyType.InsuranceTypeId=Lead.PolicyTypeID
		LEFT JOIN LeadStatus ON LeadStatus.LeadStatusID=Lead.LeadStatus
		WHERE 
			ISNULL(Lead.IsDeleted,0)<>1 
			AND 
			(
				''''''+CONVERT(VARCHAR(50), @SearchTerm)+'''''' IS NULL OR FirstName LIKE ''''%''''+CONVERT(VARCHAR(50), @SearchTerm)+''''%''''
			)
			AND (
				(@LeadListMode = ''''1'''' AND Lead.ConvertedCustomerID IS NOT NULL)
				OR (@LeadListMode <> ''''1'''' AND Lead.ConvertedCustomerID IS NULL)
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
	,@LeadListMode=@LeadListMode
   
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
	@SortExp varchar(50)=''1 ASC'',
	@LeadListMode varchar(10)=''0''
AS  
BEGIN  
 SET NOCOUNT ON;  
   
 DECLARE @sql NVARCHAR(MAX);  
 DECLARE @params NVARCHAR(MAX)=N''@PageNumber INT,@PageSize INT,@SearchTerm VARCHAR(50),@SortExp VARCHAR(50),@LeadListMode VARCHAR(10)'';  
  
SELECT COUNT(*) AS TotalRecords FROM LeadManagement WHERE ISNULL(IsDeleted,0)<>1 
	AND 
	(
		''''+CONVERT(VARCHAR(50), @SearchTerm)+'''' IS NULL OR FirstName LIKE ''%''+CONVERT(VARCHAR(50), @SearchTerm)+''%''
	)
	AND (
		(@LeadListMode = ''1'' AND ConvertedCustomerID IS NOT NULL)
		OR (@LeadListMode <> ''1'' AND ConvertedCustomerID IS NULL)
	)

 SET @sql=N''  
  SELECT 
		[LeadID]
		,[FirstName]
		,[LastName]
		,[PhoneNumber]
		,LeadStatus.[LeadStatus]
		,[AssignedTo]
		,[InquiryDate]
		,[NextFollowUpDate]
		,[Notes]
		,[Address]
		,PolicyType.[InsuranceType]  AS PolicyType
		,Lead.[ConvertedCustomerID]
		,(SELECT TOP 1 Cust.[EncryptedCustomerId]
			FROM CustomersInfo Cust
			WHERE Cust.LeadID = Lead.LeadID AND ISNULL(Cust.IsDeleted,0)<>1
			ORDER BY Cust.CustomerID) AS EncryptedCustomerId
		FROM LeadManagement Lead
		LEFT JOIN InsuranceTypeMaster PolicyType ON PolicyType.InsuranceTypeId=Lead.PolicyTypeID
		LEFT JOIN LeadStatus ON LeadStatus.LeadStatusID=Lead.LeadStatus
		WHERE 
			ISNULL(Lead.IsDeleted,0)<>1 
			AND 
			(
				''''''+CONVERT(VARCHAR(50), @SearchTerm)+'''''' IS NULL OR FirstName LIKE ''''%''''+CONVERT(VARCHAR(50), @SearchTerm)+''''%''''
			)
			AND (
				(@LeadListMode = ''''1'''' AND Lead.ConvertedCustomerID IS NOT NULL)
				OR (@LeadListMode <> ''''1'''' AND Lead.ConvertedCustomerID IS NULL)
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
	,@LeadListMode=@LeadListMode
   
END  
')end
