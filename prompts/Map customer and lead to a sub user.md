Prompt name: Map customer and lead to a sub user

Act as a Principal .NET solution architect. While an Agency Admin saves a customer or a lead, let them choose one sub user of their own agency and store that person on the record. Follow Insurance-Sys-Management/Architecture.md and the .cursor/rules already in the repository. Do not build a performance report.

CURRENT FACTS

development-copy already stores this id. CustomerEntity.UserId and LeadEntity.UserId are nullable ints. Migration 20261204031710_AddUserIdToCustomerAndLead exists. 012_CustomerAndLead_UserId.sql adds the columns and the nonclustered indexes when they are absent. Customer_GetAll.sql, Lead_GetAll.sql, and 001_TenentDB_Schema.sql already select UserId. Do not add a column, a migration, a script, an index, or a list-page column.

Login users live in the master table AgencyUsers. ClaimTypes.NameIdentifier is that user's UserId. The AgencyId claim is the agency. Sub users are AgencyUsers rows with IsSubUser = true and Role = Agent (Roles.Agent). Tenant databases do not contain AgencyUsers. UserId is not a foreign key. Do not add a constraint from a tenant database to the master database.

The insert path stamps the signed-in user today, and an edit keeps that value:

- CustomerController.SaveOrUpdateCustomer sets customer.UserId = User.GetCreatorAgencyUserId() only when the customer is new. GetCreatorAgencyUserId returns null for SuperAdmin and for a missing or non-positive NameIdentifier.
- LeadController.SaveLead sets lead.UserId = User.GetCreatorAgencyUserId() only on insert.
- CustomerRepository.UpdateCustomerAsync assigns columns one by one and does not assign UserId.
- LeadRepository.UpdateAsync loads the existing lead and copies existing.UserId onto the posted lead before EFLeads.Update.
- ViewModelDtoMapping ignores UserId on LeadViewModel to LeadEntity and on CustomerViewModel to CustomerEntity. The reverse maps do not ignore it. CustomerViewModel and LeadViewModel do not yet have UserId.
- ISubUsersService.GetSubUserByIdAsync returns one AgencyUsers row for that UserId and AgencyId when it is not deleted and IsSubUser is true. It does not filter IsActive and it does not filter Role. It returns null for a deleted row.
- LeadController.GetUserDropdown still returns the placeholders "Default User" and "User 2" for LeadManagement.AssignedTo. Leave that dropdown, that method, and AssignedTo unchanged.

CustomerController allows SuperAdmin and AgencyAdmin. LeadController also allows Agent. Do not give Agents access to customers.

WHO CAN CHOOSE

Show the Sub user dropdown only when the signed-in role is AgencyAdmin and the AgencyId claim is a positive int.

- An Agent saving a lead does not see the dropdown. On insert, store that Agent's ClaimTypes.NameIdentifier through the existing GetCreatorAgencyUserId. On update, keep the UserId already stored. Ignore any UserId posted by an Agent.
- SuperAdmin has no agency. Do not load sub users and do not show the dropdown. On insert store null. On update keep the stored UserId. Ignore a posted UserId.
- A customer created from a lead uses the customer form's own choice. Do not copy the lead's UserId or AssignedTo.

THE DROPDOWN

Add GetActiveSubUsersAsync(int agencyId) to ISubUsersService and implement it in SubUsersRepository against MasterDbContext. Return a type that exposes only UserId and a display label. Do not return AgencyUsersEntity and do not read PasswordHash or PasswordSalt. The query filters AgencyId, IsSubUser = true, Role = (int)Roles.Agent, IsDeleted = false, and IsActive = true. Display FirstName and LastName when either is present, otherwise DisplayName, otherwise Username. Order by that label.

On an edit, if the stored UserId belongs to this agency and that person is a sub user but is inactive or deleted, add that one person to the list with " (Inactive)" on the label. Do not list any other inactive or deleted user. GetSubUserByIdAsync cannot load a deleted row, so this one lookup may read that row directly. Do not change GetSubUserByIdAsync, and do not change sub-user create, edit, or the sub-user grid.

Customer form: Views/Customer/AddEditCustomer.cshtml, Customer Details card, in the same form-group row as Gender, using TwoColsHorizontalDropdown. Label "Sub user". First option is blank and the field is not required.

Lead form: Views/Customer/AddEditLeads.cshtml, Basic Information accordion, after Company and before Assignee, using AccordianBaseDropdown. Label "Sub user". First option is blank and the field is not required.

Put int? UserId on CustomerViewModel and LeadViewModel. Keep the existing AutoMapper ignore from each view model to its entity, and set the resolved UserId after Map. Leave the entity-to-view-model maps so an edit receives the stored UserId. Rebuild the select list from PopulateCountryStateDropdownsAsync and from LeadController.BindDropdowns, which already run on GET and on an invalid POST. Do not map the select list onto the entity.

HOW A SAVE RESOLVES USERID

Resolve the value before the repository writes the row. Never trust the posted number by itself. Treat a missing value or 0 as blank.

Accept a posted UserId only when the signed-in user is an AgencyAdmin and the id is an active sub user of the signed-in AgencyId from GetActiveSubUsersAsync. An inactive or deleted sub user of this agency is acceptable only when that same id is already stored on the record being edited. Any other posted id fails validation with "Select a sub user from this agency." and the form is shown again with the dropdown rebuilt.

When the posted value is blank:

- Insert by an AgencyAdmin stores that AgencyAdmin's own UserId.
- Update by an AgencyAdmin keeps the UserId already on the row, including null.
- Insert by an Agent stores the Agent's own UserId.
- Update by an Agent or by SuperAdmin keeps the stored UserId.

Replace the insert stamp. SaveOrUpdateCustomer must store the resolved value instead of calling GetCreatorAgencyUserId on every insert. SaveLead must do the same. A blank AgencyAdmin insert may still use GetCreatorAgencyUserId for that admin's own id.

PERSISTENCE

CustomerRepository.UpdateCustomerAsync assigns the UserId the controller resolved. It must no longer leave UserId untouched, or an Agency Admin's selection would be discarded. Do not assign a raw posted value.

LeadRepository.UpdateAsync must stop copying existing.UserId over the entity. Persist the UserId already resolved on the lead. AddAsync already persists UserId on insert.

Rows that already exist stay null until an AgencyAdmin selects a sub user. Do not backfill them. Editing a name, a phone, or AssignedTo without a new Sub user selection must not change UserId.

ARCHITECTURE NOTE

In Architecture.md, replace the statement that an update always preserves the creator. State that CustomersInfo.UserId and LeadManagement.UserId store an AgencyUsers.UserId, that an Agency Admin may map the record to an active sub user of the same agency, that a blank choice keeps the creator on insert and the stored value on update, and that an Agent cannot choose a different user. Note that LeadManagement.AssignedTo is unchanged and that 012_CustomerAndLead_UserId.sql is unchanged.

BOUNDARIES

- Do not add a performance page, a chart, or a filter by user.
- Do not change authorization, customer encryption, or the Assignee placeholder.
- Do not add a NuGet package, a test project, or a migration.
- Do not edit InsureSysManagement_Default.bak and do not run dotnet ef database update.
- Do not run the web app. .cursor/rules/change-discipline.mdc leaves verification to the developer.
- Do not log the user id as a new information message.
- New public members get a short XML summary that says the value is the mapped AgencyUsers.UserId.
- prompts/Map customer and lead to a sub user.md is an earlier draft. Replace that file with this prompt. Do not add a second prompt file.

DONE WHEN

- An Agency Admin saving a customer or a lead sees only the active Agent sub users of their own agency, and choosing one stores that UserId.
- Leaving Sub user blank on a new record stores the Agency Admin's own UserId. Leaving it blank on an edit keeps the stored UserId.
- A posted UserId from another agency, or a user who is not an active sub user, is rejected and nothing is saved. The one exception is the inactive or deleted sub user already stored on the record being edited.
- An Agent saving a lead does not see Sub user. A new lead stores the Agent's UserId. Editing that lead does not move UserId.
- The Assignee dropdown still offers Default User and User 2, and AssignedTo is unchanged.
- The customer list and the lead list show the same columns as they do now.
- SuperAdmin sees no Sub user dropdown, and a customer that SuperAdmin creates stores a null UserId.
- No second UserId column and no new migration.

Open one pull request from branch map-customer-lead-to-subuser into development-copy. If the change cannot be completed inside the current architecture, stop and do not open a pull request.
