Prompt name: Map customer and lead to a sub user

Act as a Principal .NET solution architect. While an Agency Admin saves a customer or a lead, let them choose one sub user of their own agency and store that person on the record. Follow Insurance-Sys-Management/Architecture.md. Do not build a performance report.

WHAT IS STORED

Login users live in the master table AgencyUsers. ClaimTypes.NameIdentifier is that user's UserId. The AgencyId claim is the agency. Sub users are AgencyUsers rows with IsSubUser = true and Role Agent. Tenant databases do not contain AgencyUsers.

CustomersInfo.UserId and LeadManagement.UserId are nullable ints. They store AgencyUsers.UserId of the mapped person. They are not foreign keys. Do not add a constraint from a tenant database to the master database.

If those two columns are already present, keep them. If they are not, add them. Do not add a second owner column.

LeadManagement.AssignedTo stays the assignee. The lead form already has an Assignee dropdown filled by LeadController.GetUserDropdown with the placeholder items "Default User" and "User 2". Leave that dropdown, that method, and AssignedTo unchanged. The new choice is a separate field.

WHO CAN CHOOSE

Show the Sub user dropdown only when the signed-in role is AgencyAdmin and the AgencyId claim is a positive int.

- An Agent saving a lead does not see the dropdown. On insert, store that Agent's ClaimTypes.NameIdentifier. On update, keep the UserId already stored. Ignore any UserId posted by an Agent.
- SuperAdmin has no agency. Do not load sub users and do not show the dropdown. On insert store null. On update keep the stored UserId. Ignore a posted UserId.
- CustomerController remains SuperAdmin and AgencyAdmin only. Do not give Agents access to customers.

THE DROPDOWN

Add GetActiveSubUsersAsync(int agencyId) to ISubUsersService and implement it in SubUsersRepository against MasterDbContext. Return only UserId and a display name. The query filters AgencyId, IsSubUser = true, IsDeleted = false, and IsActive = true. Do not read password hash or salt. Display FirstName and LastName when either is present, otherwise DisplayName, otherwise Username. Order by that label.

On an edit, if the stored UserId belongs to this agency but that sub user is inactive or deleted, add that one person to the list with " (Inactive)" on the label so the current mapping stays visible. Do not list any other inactive user.

Customer form: Views/Customer/AddEditCustomer.cshtml, Customer Details card, same row as Gender, using TwoColsHorizontalDropdown. Label "Sub user". First option is blank and the field is not required.

Lead form: Views/Customer/AddEditLeads.cshtml, Basic Information accordion, after Company, using AccordianBaseDropdown. Label "Sub user". First option is blank and the field is not required.

Put int? UserId on CustomerViewModel and LeadViewModel. Rebuild the select list on every GET and on every invalid POST. Do not map the select list onto the entity.

HOW A SAVE RESOLVES USERID

Resolve the value in CustomerController.SaveCustomer and LeadController.SaveLead before the repository writes the row. Never trust the posted number by itself.

Accept a posted UserId only when the signed-in user is an AgencyAdmin and GetSubUserByIdAsync confirms that id is a sub user of the signed-in AgencyId. An inactive sub user is acceptable only when that same id is already stored on the record being edited. Any other posted id fails validation with "Select a sub user from this agency." and the form is shown again.

When the posted value is blank:

- Insert by an AgencyAdmin stores that AgencyAdmin's own UserId.
- Update by an AgencyAdmin keeps the UserId already on the row, including null.
- Insert by an Agent stores the Agent's own UserId.
- Update by an Agent or by SuperAdmin keeps the stored UserId.

A customer created from a lead uses the customer form's own choice. Do not copy the lead's UserId.

PERSISTENCE

CustomerRepository.UpdateCustomerAsync assigns columns one by one. Assign the UserId the controller resolved. Do not assign a raw posted value.

LeadRepository.UpdateAsync attaches the posted lead and would overwrite UserId with a default. Set the resolved UserId on the entity before that update. AddAsync persists the resolved UserId on insert.

Rows that already exist stay null until an AgencyAdmin selects a sub user. Do not backfill them. Editing a name, a phone, or AssignedTo without a new Sub user selection must not change UserId.

SCHEMA

Change EfdbContext only when the columns are missing. Do not change MasterDbContext.

From InsuranceSys.Infrastructure, add the migration only if the columns are not already in a migration, and do not apply it:

dotnet ef migrations add AddUserIdToCustomerAndLead --context EfdbContext --startup-project ../InsureSys.WebApp

Add a tenant script under InsuranceSys.Infrastructure/App_Data/SPs that adds nullable int UserId to dbo.CustomersInfo and dbo.LeadManagement only when the column is absent, plus a nonclustered index on each new column. Update InsuranceSys.Infrastructure/App_Data/Schema/001_TenentDB_Schema.sql so a new schema script includes both columns. Do not edit InsureSysManagement_Default.bak and do not run dotnet ef database update.

LIST QUERIES

Customer_GetAll and Lead_GetAll build their row SQL in both the CREATE and the ALTER body. Include UserId in each SELECT and in the customer GROUP BY if it is not already there. Do not add a column to either list page. Paging, search, and sort stay as they are.

ARCHITECTURE NOTE

In Architecture.md, state that CustomersInfo.UserId and LeadManagement.UserId store an AgencyUsers.UserId, that an Agency Admin may map the record to an active sub user of the same agency, that a blank choice keeps the creator on insert and the stored value on update, and that an Agent cannot choose a different user. Note that LeadManagement.AssignedTo is unchanged.

BOUNDARIES

- Do not add a performance page, a chart, or a filter by user.
- Do not change sub-user create, edit, or the sub-user grid.
- Do not change authorization, customer encryption, or the Assignee placeholder.
- Do not log the user id as a new information message.
- New members get a short XML summary that says the value is the mapped AgencyUsers.UserId.

DONE WHEN

- An Agency Admin saving a customer or a lead sees only the active sub users of their own agency, and choosing one stores that UserId.
- Leaving Sub user blank on a new record stores the Agency Admin's own UserId. Leaving it blank on an edit keeps the stored UserId.
- A posted UserId from another agency, or a user who is not a sub user, is rejected and nothing is saved.
- An Agent saving a lead does not see Sub user. A new lead stores the Agent's UserId. Editing that lead does not move UserId.
- The Assignee dropdown still offers Default User and User 2, and AssignedTo is unchanged.
- The customer list and the lead list show the same columns as they do now.
- SuperAdmin sees no Sub user dropdown, and a customer that SuperAdmin creates stores a null UserId.

