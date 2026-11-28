Prompt name: Policy renewal reminder preferences

Act as a Principal .NET solution architect. Add two switches on every policy that decide whether a user may send a renewal SMS and a renewal email for that policy. Follow Insurance-Sys-Management/Architecture.md. Do not send any message in this prompt, and do not add a schedule.

WHAT THE SWITCHES MEAN

Customer.SmsReminderEnabled and Customer.EmailReminderEnabled already exist on the customer form. They stay the customer-level channel switches for birthday and anniversary as well as renewal.

These new switches are policy-level and apply only when someone sends a renewal reminder for that policy:

- RenewalSmsEnabled. Label "Renewal SMS".
- RenewalEmailEnabled. Label "Renewal Email".

Both are bool, default true, on PolicyDetails and on PolicyBasicDetailsViewModel. A new policy opens with both switches on. An existing policy that has no stored value is treated as on.

WHERE THEY APPEAR

Architecture.md says fields shared by every insurance type are rendered once in Views/Customer/_CommonPolicyDetails.cshtml, with the prefix {PolicyType}Policies[{index}].BasicDetails. Motor, Health, Life, Personal Accident, Fire, Burglary, and Standard already include that partial.

Add one row under the Dealer / SM row:

@Html.TwoColsHorizontalFormCheckBox("Renewal SMS", "RenewalSmsEnabled")
@Html.TwoColsHorizontalFormCheckBox("Renewal Email", "RenewalEmailEnabled")

TwoColsHorizontalFormCheckBox already emits the hidden false field plus the checkbox, so an unchecked switch posts false. Do not add a second hidden input. Do not copy the switches into the product partials.

PERSISTENCE

PolicyFormPersistence.CopyForSave and CustomerRepository.UpdatePolicyDetailsAsync assign PolicyDetails columns by hand. Copy and assign RenewalSmsEnabled and RenewalEmailEnabled in both methods. A property missing from either method is saved as false.

AddPolicyDetails maps PolicyBasicDetailsViewModel to PolicyDetailsEntity by matching names. Do not ignore the new properties in ViewModelDtoMapping.

Set the view-model defaults to true. In CreateBlankViewModel paths, a new PolicyBasicDetailsViewModel must keep those defaults so GetPolicyPartial renders both switches on.

SCHEMA

Tenant table PolicyDetails only. Do not change MasterDbContext.

From InsuranceSys.Infrastructure, add the migration and do not apply it:

dotnet ef migrations add AddPolicyRenewalReminderFlags --context EfdbContext --startup-project ../InsureSys.WebApp

Also add a tenant script under InsuranceSys.Infrastructure/App_Data/SPs that adds RenewalSmsEnabled and RenewalEmailEnabled as bit not null with default 1 only when each column is absent. Do not edit InsureSysManagement_Default.bak.

ARCHITECTURE NOTE

In the Customer Policies UI section of Architecture.md, name RenewalSmsEnabled and RenewalEmailEnabled as PolicyDetails columns edited only in _CommonPolicyDetails. State that a renewal reminder is sent only from the dashboard, and only when the matching policy switch is on. The customer SMS and Email switches remain the channel switches.

BOUNDARIES

- Do not add a sender, a hosted service, a log table, or a Settings change.
- Do not change customer SmsReminderEnabled or EmailReminderEnabled.
- Do not add the switches to the lead form.
- New members get a short XML summary.

DONE WHEN

- Every policy form shows Renewal SMS and Renewal Email, both on for a new policy.
- Turning Renewal Email off, saving, and reopening keeps Renewal SMS on and Renewal Email off. The other policy fields are unchanged.
- A policy saved before the columns existed reopens with both switches on.
- Motor and one non-motor template both persist the switches.