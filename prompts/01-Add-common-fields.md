Act as a Principal .NET solution architect. Add two common policy fields to every insurance type by extending the shared policy-details path described in Insurance-Sys-Management/Architecture.md. Do not add them to Motor, Health, Life, Personal Accident, Fire, Burglary, or Standard separately.

FIELDS

- Policy term, in whole years. Property name PolicyTermYears. Label "Policy Term (Years)".
- Premium payment term, in whole years. Property name PremiumPaymentTermYears. Label "Premium Payment Term (Years)".

Both are optional. An existing policy with no value still loads and saves. When a value is entered it is an integer from 1 to 100. When both values are entered, premium payment term is less than or equal to policy term. Show that comparison failure on PremiumPaymentTermYears.

WHERE THEY LIVE

Architecture.md says shared policy fields are rendered once by Views/Customer/_CommonPolicyDetails.cshtml and bound with the prefix {PolicyType}Policies[{index}].BasicDetails. Every template partial already includes that partial, so one row there shows the fields on Motor, Health, Life, Personal Accident, Fire, Burglary, and Standard.

Place the new row directly under the Policy Start Date / Policy Due Date row. Use a whole-number text input. Do not call TwoColsHorizontalFormDecimal and do not set data-decimal="true". customer-policies.js reformats every data-decimal input, which would turn a year into a premium. If no whole-number helper exists, add TwoColsHorizontalFormWholeNumber next to TwoColsHorizontalFormDecimal in HtmlHelpers, with the same column classes, placeholder "0", no decimal attribute, and the validation message when required is false. Keep maximum-length-setup off these two inputs.

PERSISTENCE

Store both values on the tenant table PolicyDetails. Add nullable int properties to InsuranceSys.Domain/Entities/PolicyDetailsEntity.cs and the same properties to InsureSys.WebApp/Models/PolicyBasicDetailsViewModel.cs. Do not add them to PolicyPaymentDetails, vehicle details, or any product view model.

These two methods assign PolicyDetails columns by hand. A new property that is missing from either method is dropped on save:

- PolicyFormPersistence.CopyForSave must copy PolicyTermYears and PremiumPaymentTermYears.
- CustomerRepository.UpdatePolicyDetailsAsync must assign both onto the tracked row.

AddPolicyDetails maps the view model with AutoMapper and inserts the entity. The existing CreateMap between PolicyBasicDetailsViewModel and PolicyDetailsEntity maps same-named properties. Do not ignore the new properties.

SCHEMA

This is tenant data. Change EfdbContext only. Do not change MasterDbContext.

From InsuranceSys.Infrastructure, add the migration and do not apply it:

dotnet ef migrations add AddPolicyTermYears --context EfdbContext --startup-project ../InsureSys.WebApp

Also add a tenant script under InsuranceSys.Infrastructure/App_Data/SPs that adds PolicyTermYears and PremiumPaymentTermYears as nullable int columns on dbo.PolicyDetails only when each column is absent. Existing agencies are restored from InsureSysManagement_Default.bak, so the script is the update path for a database that already exists. Do not edit the bak and do not run dotnet ef database update.

VALIDATION

On PolicyBasicDetailsViewModel:

- [Range(1, 100)] on each property, with a message that the value is whole years from 1 to 100.
- When both have a value and PremiumPaymentTermYears is greater than PolicyTermYears, reject the model. Implement that check on the view model with IValidatableObject, or the same validation style already used on policy view models. The message is "Premium payment term cannot be longer than the policy term."

Empty values stay valid.

ARCHITECTURE NOTE

In Architecture.md, extend the shared-fields bullet under Customer Policies UI so it names PolicyTermYears and PremiumPaymentTermYears as columns of PolicyDetails, edited only in _CommonPolicyDetails.

BOUNDARIES

- Do not add a handler, a template, or a product partial.
- Do not add the fields to the lead form, the customer list, or the dashboard.
- Do not change premium, date, insurer, dealer, or SM behavior.
- New members get a short XML summary. Match the C# style already used on PolicyBasicDetailsViewModel and PolicyDetailsEntity.

DONE WHEN

- Every policy form, including one added through GetPolicyPartial, shows both year fields under the policy dates.
- Saving 10 and 10, reopening the policy, and saving again keeps both values on Motor and on at least one non-motor template.
- Saving premium payment term 15 with policy term 10 returns the comparison message and keeps the posted values on the form.
- Saving a policy that leaves both fields blank still succeeds, including a policy that was stored before the columns existed.
- PolicyDetails has the two nullable int columns. No product-specific table has them.