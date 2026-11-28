Prompt name: Agency email and SMS settings

Act as a Principal .NET solution architect. Finish the Settings page so an agency can store and test its own email and SMS configuration. Follow Insurance-Sys-Management/Architecture.md. Do not send a customer birthday, anniversary, or renewal message in this prompt. Do not add a schedule. Do not read the policy renewal switches. Customer sends are a later dashboard action.

CURRENT FACTS

- SettingController.Index is GET only. It returns a new SettingsViewModel. The comment says save and test-email are deferred.
- The page is authorized for SuperAdmin and AgencyAdmin. SuperAdmin has no AgencyId and must never open a tenant database.
- EmailSettingsViewModel already has SMTP host, port, username, password, timeout, domain, SSL, send-as address, and reporting address. SettingsViewModel.TestRecipientEmail is the test recipient.
- wwwroot/js/pages/setting/_setting.js binds the buttons as Phase 1 placeholders. There is no MailKit package and no SMS client.
- Encrypt secrets with the existing Cryptography helper. Do not invent a second cipher.

SETTINGS STORE

Add one tenant row, not a master row.

- Entity AgencyCommunicationSettingsEntity, table AgencyCommunicationSettings, on EfdbContext only.
- One row per tenant database. Columns for every current email field, plus SmsEnabled (bool), SmsGatewayUrl, SmsSenderId, and SmsApiKeyProtected.
- SmtpPassword and SmsApiKey are stored only as ciphertext from Cryptography. Never store them in AgencyDetails, appsettings, or a log.
- Add an EF migration for EfdbContext and do not run it: dotnet ef migrations add AddAgencyCommunicationSettings --context EfdbContext --startup-project ../InsureSys.WebApp from InsuranceSys.Infrastructure.
- Add a tenant script under InsuranceSys.Infrastructure/App_Data/SPs that creates the table when it is missing. Do not edit InsureSysManagement_Default.bak.

APPLICATION SHAPE

- IAgencyCommunicationSettingsService in InsuranceSys.Application/Interface. Implement it in Infrastructure and register it Scoped in Program.cs RegisterDependency().
- GetAsync returns the row with both secrets replaced by empty strings.
- SaveAsync for email updates the SMTP fields. An empty posted password keeps the stored ciphertext. A new password is encrypted before write.
- SaveSmsAsync does the same for the SMS fields. An empty posted API key keeps the stored ciphertext.
- IEmailSender.SendAsync(host settings, to, subject, plainTextBody). Implement SMTP in Infrastructure. A new MailKit package is acceptable. Do not use a hardcoded host.
- ITextMessageSender.SendAsync(sms settings, toPhone, plainTextBody). Implement one HTTP POST to SmsGatewayUrl with the decrypted key in a header named X-Api-Key and a JSON body of sender, to, and text. If SMS is disabled or the URL is empty, return a failed result and do not throw.
- Decrypt only inside the sender, immediately before the network call. Do not put the plaintext on the view model after the post.

SETTINGS PAGE

AgencyAdmin:

- GET Settings loads the saved row. Password and API key inputs stay blank.
- POST SaveEmailSettings and POST SaveSmsSettings, both with ValidateAntiForgeryToken, Roles AgencyAdmin only.
- POST SendTestEmail sends one plain message to TestRecipientEmail using the saved SMTP settings. POST SendTestSms sends one plain message to a new TestRecipientPhone field. The test message body says it is a settings test. It is not a renewal, birthday, or anniversary message.
- Wire the existing buttons in _setting.js to these posts. Keep the search and section navigation. Show success or the sender's error with toastr. Do not reload the page over a validation failure.

SuperAdmin:

- GET still renders the page.
- Any save or test post returns the existing access-denied path. Do not resolve a tenant connection for SuperAdmin.

Update the Architecture.md Settings section so it describes this persisted tenant configuration and the two sender interfaces. Remove the statement that save and test are deferred. State that Settings configures the agency gateway only. Customer reminders are sent by a person from the dashboard.

BOUNDARIES

- Do not add a hosted service, a message log, or a customer send action.
- Do not change customer reminder checkboxes, policy forms, or the dashboard reminder button.
- Do not log the SMTP password, the SMS key, the message body, or a full phone number.
- New public types and members get a short XML summary.

DONE WHEN

- An AgencyAdmin can save SMTP settings, leave the password blank on the next save, and still send a test email.
- An AgencyAdmin can save an SMS gateway and send a test SMS. With SMS disabled, the test reports that SMS is not configured and no HTTP call is made.
- The Settings form never displays a stored password or API key.
- SuperAdmin cannot save or send.
- No customer receives a renewal, birthday, or anniversary message from this change.