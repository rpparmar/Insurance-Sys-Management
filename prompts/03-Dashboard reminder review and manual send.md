Prompt name: Dashboard reminder review and manual send

Act as a Principal .NET solution architect. Replace the sample upcoming-renewals list with a live review list, and send a reminder only when a user clicks Send reminder on that row. Follow Insurance-Sys-Management/Architecture.md. There is no clock, no hosted service, and no automatic send.

Run this after Policy renewal reminder preferences and Agency email and SMS settings.

WHO CAN USE IT

DashboardController is authorized for SuperAdmin, AgencyAdmin, and Agent. SuperAdmin has no tenant database.

- AgencyAdmin and Agent see rows from their own tenant, resolved the same way any other tenant page resolves AgencyId.
- SuperAdmin sees the existing empty state for this card. The send action rejects SuperAdmin without opening a tenant database.
- Stat tiles and both sales charts stay on the static sample from DashboardViewModel.CreatePhaseOneSample. Do not replace those.

REVIEW LIST

Keep the card, the KTDatatable, the search box, and the kind filter. Change the subtitle to "Policies due in 30 days, and birthdays or anniversaries in the next 7 days". Dates use Asia/Kolkata.

Show one row for each of these:

- A non-deleted, active policy for a non-deleted, active customer whose PolicyDueDate is today or within the next 30 days. Kind is Due. Include the policy type, insurer, policy number, due date, and last premium.
- A non-deleted, active customer whose DOB month and day falls today or within the next 7 days. Kind is Birthday. A 29 February date is shown on 28 February when the year is not a leap year. Policy type, insurer, policy number, and premium are blank.
- The same window and leap-year rule for Customer.AnniversaryDate. Kind is Anniversary.

Extend PremiumObligationKind with Birthday and Anniversary. Add those two choices to the existing All / Due / Renewal filter, and keep Due. Do not keep a separate Renewal kind unless a row is already classified that way. New policy rows use Due.

The JSON island for the datatable must include, for each row: the existing display fields, the occasion, an encrypted customer id produced with Cryptography.EncryptUtf16UrlSafe, and the policy id only for a Due row. Do not put a raw CustomerID in the payload. Assign SerialNumber while building the list. Remove the ten hard-coded sample rows from CreateUpcomingRenewals.

MANUAL SEND

wwwroot/js/pages/dashboard/upcoming-renewals-datatable.js currently calls preventDefault on .js-dashboard-send-reminder and sends nothing. Replace that click with one POST to Dashboard/SendReminder. Send the anti-forgery token, the encrypted customer id, the occasion, and the policy id when the row is a Due row.

Dashboard/SendReminder is HttpPost, ValidateAntiForgeryToken, and limited to AgencyAdmin and Agent.

On that click, send every channel the row allows. Do not show a second chooser.

- Due, SMS: Customer.SmsReminderEnabled, a 10-digit Phone, and PolicyDetails.RenewalSmsEnabled.
- Due, Email: Customer.EmailReminderEnabled, a valid Email, and PolicyDetails.RenewalEmailEnabled.
- Birthday or Anniversary, SMS: Customer.SmsReminderEnabled and a 10-digit Phone. Ignore the policy switches.
- Birthday or Anniversary, Email: Customer.EmailReminderEnabled and a valid Email. Ignore the policy switches.

A channel that is off or has no address is skipped. The other channel still sends. A failed email does not cancel the SMS, and the reverse.

Use the same plain-text templates for every send. Keep them in a constants class under InsuranceSys.Application. Include the customer's first name. The due template also includes the policy number and the due date as dd MMM yyyy. Subjects are "Policy renewal reminder", "Happy birthday", and "Happy anniversary". Do not build HTML and do not take the message text from the request. Call the existing IEmailSender and ITextMessageSender. Do not add a gateway implementation in the dashboard.

LOG

Add tenant table CustomerNotificationLog on EfdbContext so a second click does not send the same reminder again:

- CustomerNotificationLogId, CustomerId, nullable PolicyId, Channel (Email or Sms), Occasion (Due, Birthday, or Anniversary), OccasionDate, SentOnUtc, Status (Sent, Failed, or Skipped), and a short FailureReason.
- Unique index on CustomerId, PolicyId, Channel, Occasion, OccasionDate. Use 0 for PolicyId on birthday and anniversary.
- OccasionDate for a Due row is the policy due date. For a birthday or anniversary it is the occurrence date in the current Kolkata year.
- If a Sent row already exists for that key, do not call the sender. Return a message the page can show with toastr: "Reminder already sent."
- A Skipped channel is recorded and is not a success toast by itself. If every channel is skipped, tell the user which switches or addresses blocked it. If at least one channel sends, show success and name any skipped channel.

Add the EF migration AddCustomerNotificationLog for EfdbContext and do not run it. Add a matching create-if-missing script under InsuranceSys.Infrastructure/App_Data/SPs. Do not edit the bak and do not change MasterDbContext.

After a successful post, leave the row on the list. The user is reviewing the same page. The next click for a sent channel returns "Reminder already sent."

ARCHITECTURE NOTE

Add a short subsection to Architecture.md. The dashboard review list is loaded from the signed-in agency's tenant. A person sends the reminder from the row. Renewal uses the customer channel switch and the matching policy switch. Birthday and anniversary use the customer channel switch only. There is no scheduled send. Each attempt writes one log row per customer, policy, channel, occasion, and date.

BOUNDARIES

- Do not register a BackgroundService, Hangfire, or Quartz.
- Do not send during dashboard GET.
- Do not change the Settings page, the customer form, or the policy form.
- Do not log passwords, API keys, message bodies, or full phone numbers.
- New public types and members get a short XML summary.

DONE WHEN

- An AgencyAdmin opening the dashboard sees real due policies, birthdays, and anniversaries for that agency. The sample people are gone. Charts and stat tiles are unchanged.
- Clicking Send reminder on a due row with both email switches on sends one email and writes a Sent row. Clicking it again does not send a second email.
- The same due row with Renewal Email off sends no email. If Renewal SMS and the customer SMS switch are on, it still sends the SMS.
- A birthday row ignores the policy switches and follows the customer switches.
- SuperAdmin sees no tenant rows and cannot send.
- No message leaves the system unless someone clicked Send reminder or used the Settings test buttons.