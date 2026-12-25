using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using InsuranceSys.Infrastructure.Messaging;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.EntityFrameworkCore;

namespace InsuranceSys.Infrastructure.Repositories
{
    /// <summary>
    /// Stores one agency gateway row in the current tenant database and sends settings tests.
    /// Ciphertext is not returned to the caller.
    /// </summary>
    public class AgencyCommunicationSettingsRepository : SharedEFdbContextRepositoryBase, IAgencyCommunicationSettingsService
    {
        #region Fields & Constants

        private readonly IEmailSender _emailSender;
        private readonly ITextMessageSender _textMessageSender;
        private readonly IWhatsAppMessageSender _whatsAppMessageSender;
        private readonly IMessagingProviderRegistry _registry;
        private readonly IMessageTemplateRenderer _templateRenderer;

        #endregion

        #region Constructor

        /// <summary>
        /// Creates the repository for the current request's tenant database.
        /// </summary>
        public AgencyCommunicationSettingsRepository(
            IEFdbContextProvider contextProvider,
            IEmailSender emailSender,
            ITextMessageSender textMessageSender,
            IWhatsAppMessageSender whatsAppMessageSender,
            IMessagingProviderRegistry registry,
            IMessageTemplateRenderer templateRenderer) : base(contextProvider)
        {
            _emailSender = emailSender;
            _textMessageSender = textMessageSender;
            _whatsAppMessageSender = whatsAppMessageSender;
            _registry = registry;
            _templateRenderer = templateRenderer;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the saved row with secrets cleared, or an empty model when no row exists.
        /// </summary>
        public async Task<AgencyCommunicationSettingsDto> GetAsync(CancellationToken cancellationToken)
        {
            var entity = await ExecuteReadAsync(context => LoadAsync(context, cancellationToken)).ConfigureAwait(false);
            var templates = await ExecuteReadAsync(context => LoadTemplatesAsync(context, cancellationToken)).ConfigureAwait(false);
            if (entity == null)
            {
                return new AgencyCommunicationSettingsDto
                {
                    Templates = templates
                };
            }

            var smsKey = string.IsNullOrWhiteSpace(entity.SmsProviderKey)
                ? Constants.CommunicationSettings.GenericProviderKey
                : entity.SmsProviderKey;
            var smsFields = ReadPublicFields(entity.SmsProviderConfigProtected, smsKey, NotificationChannel.Sms);
            var whatsAppFields = ReadPublicFields(entity.WhatsAppProviderConfigProtected, entity.WhatsAppProviderKey, NotificationChannel.WhatsApp);

            return new AgencyCommunicationSettingsDto
            {
                Email = new AgencyEmailSettingsDto
                {
                    SmtpHost = entity.SmtpHost,
                    SmtpPort = entity.SmtpPort,
                    UserName = entity.UserName,
                    Password = string.Empty,
                    ConnectionTimeoutSeconds = entity.ConnectionTimeoutSeconds,
                    Domain = entity.Domain,
                    UseSsl = entity.UseSsl,
                    SendAsAddress = entity.SendAsAddress,
                    ReportingEmailAddress = entity.ReportingEmailAddress
                },
                Sms = new AgencySmsSettingsDto
                {
                    SmsEnabled = entity.SmsEnabled,
                    ProviderKey = smsKey,
                    SmsGatewayUrl = entity.SmsGatewayUrl,
                    SmsSenderId = entity.SmsSenderId,
                    ApiKey = string.Empty,
                    HasSavedApiKey = !string.IsNullOrEmpty(entity.SmsApiKeyProtected),
                    ProviderFields = smsFields.PublicFields,
                    SavedSecretFields = smsFields.SavedSecrets
                },
                WhatsApp = new AgencyWhatsAppSettingsDto
                {
                    WhatsAppEnabled = entity.WhatsAppEnabled,
                    ProviderKey = entity.WhatsAppProviderKey ?? string.Empty,
                    SenderId = entity.WhatsAppSenderId ?? string.Empty,
                    ProviderFields = whatsAppFields.PublicFields,
                    SavedSecretFields = whatsAppFields.SavedSecrets
                },
                AutoSendEnabled = entity.AutoSendEnabled,
                Templates = templates
            };
        }

        /// <summary>
        /// Updates SMTP fields on the single row. A blank posted password keeps the stored ciphertext.
        /// </summary>
        public Task SaveEmailAsync(AgencyEmailSettingsDto email, CancellationToken cancellationToken)
        {
            return ExecuteWriteAsync(async context =>
            {
                var entity = await LoadTrackedAsync(context, cancellationToken).ConfigureAwait(false);
                var isNew = entity == null;
                entity ??= NewSettingsRow();

                entity.SmtpHost = email.SmtpHost?.Trim() ?? string.Empty;
                entity.SmtpPort = email.SmtpPort;
                entity.UserName = email.UserName?.Trim() ?? string.Empty;
                entity.ConnectionTimeoutSeconds = email.ConnectionTimeoutSeconds;
                entity.Domain = email.Domain?.Trim() ?? string.Empty;
                entity.UseSsl = email.UseSsl;
                entity.SendAsAddress = email.SendAsAddress?.Trim() ?? string.Empty;
                entity.ReportingEmailAddress = email.ReportingEmailAddress?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(email.Password))
                    entity.SmtpPassword = Cryptography.EncryptUtf16(email.Password);

                entity.UpdatedOn = DateTime.UtcNow;
                if (isNew)
                    await context.EFAgencyCommunicationSettings.AddAsync(entity, cancellationToken).ConfigureAwait(false);

                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            });
        }

        /// <summary>
        /// Updates SMS fields on the single row. A blank posted API key keeps the stored ciphertext.
        /// </summary>
        public Task SaveSmsAsync(AgencySmsSettingsDto sms, CancellationToken cancellationToken)
        {
            return ExecuteWriteAsync(async context =>
            {
                var entity = await LoadTrackedAsync(context, cancellationToken).ConfigureAwait(false);
                var isNew = entity == null;
                entity ??= NewSettingsRow();

                var providerKey = string.IsNullOrWhiteSpace(sms.ProviderKey)
                    ? Constants.CommunicationSettings.GenericProviderKey
                    : sms.ProviderKey.Trim().ToLowerInvariant();

                entity.SmsEnabled = sms.SmsEnabled;
                entity.SmsProviderKey = providerKey;
                entity.SmsSenderId = sms.SmsSenderId?.Trim() ?? string.Empty;

                if (string.Equals(providerKey, Constants.CommunicationSettings.GenericProviderKey, StringComparison.OrdinalIgnoreCase))
                {
                    entity.SmsGatewayUrl = sms.SmsGatewayUrl?.Trim() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(sms.ApiKey))
                        entity.SmsApiKeyProtected = Cryptography.EncryptUtf16(sms.ApiKey);
                }
                else
                {
                    entity.SmsProviderConfigProtected = MergeProtectedConfig(
                        entity.SmsProviderConfigProtected,
                        sms.ProviderFields,
                        providerKey,
                        NotificationChannel.Sms);
                }

                entity.UpdatedOn = DateTime.UtcNow;
                if (isNew)
                    await context.EFAgencyCommunicationSettings.AddAsync(entity, cancellationToken).ConfigureAwait(false);

                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            });
        }

        /// <inheritdoc />
        public Task SaveWhatsAppAsync(AgencyWhatsAppSettingsDto whatsApp, CancellationToken cancellationToken)
        {
            return ExecuteWriteAsync(async context =>
            {
                var entity = await LoadTrackedAsync(context, cancellationToken).ConfigureAwait(false);
                var isNew = entity == null;
                entity ??= NewSettingsRow();

                entity.WhatsAppEnabled = whatsApp.WhatsAppEnabled;
                entity.WhatsAppProviderKey = string.IsNullOrWhiteSpace(whatsApp.ProviderKey)
                    ? null
                    : whatsApp.ProviderKey.Trim().ToLowerInvariant();
                entity.WhatsAppSenderId = whatsApp.SenderId?.Trim();
                entity.WhatsAppProviderConfigProtected = MergeProtectedConfig(
                    entity.WhatsAppProviderConfigProtected,
                    whatsApp.ProviderFields,
                    entity.WhatsAppProviderKey,
                    NotificationChannel.WhatsApp);
                entity.UpdatedOn = DateTime.UtcNow;
                if (isNew)
                    await context.EFAgencyCommunicationSettings.AddAsync(entity, cancellationToken).ConfigureAwait(false);

                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            });
        }

        /// <inheritdoc />
        public Task SaveAutoSendAsync(bool autoSendEnabled, CancellationToken cancellationToken)
        {
            return ExecuteWriteAsync(async context =>
            {
                var entity = await LoadTrackedAsync(context, cancellationToken).ConfigureAwait(false);
                var isNew = entity == null;
                entity ??= NewSettingsRow();
                entity.AutoSendEnabled = autoSendEnabled;
                entity.UpdatedOn = DateTime.UtcNow;
                if (isNew)
                    await context.EFAgencyCommunicationSettings.AddAsync(entity, cancellationToken).ConfigureAwait(false);

                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            });
        }

        /// <inheritdoc />
        public async Task<string?> SaveTemplateAsync(AgencyMessageTemplateDto template, CancellationToken cancellationToken)
        {
            var validation = _templateRenderer.ValidateTemplate(template.BodyText, template.VariableOrder);
            if (validation != null)
                return validation;

            if (!IsKnownChannel(template.Channel) || !IsKnownOccasion(template.Occasion))
                return Constants.ErrorMessages.MsgInsertFailure;

            await ExecuteWriteAsync(async context =>
            {
                AgencyMessageTemplateEntity? entity = null;
                if (template.AgencyMessageTemplateId > 0)
                {
                    entity = await context.EFAgencyMessageTemplates
                        .FirstOrDefaultAsync(row => row.AgencyMessageTemplateId == template.AgencyMessageTemplateId, cancellationToken)
                        .ConfigureAwait(false);
                }

                var isNew = entity == null;
                entity ??= new AgencyMessageTemplateEntity { CreatedOn = DateTime.UtcNow };
                entity.Channel = template.Channel.Trim();
                entity.Occasion = template.Occasion.Trim();
                entity.ProviderTemplateId = template.ProviderTemplateId.Trim();
                entity.BodyText = template.BodyText.Trim();
                entity.VariableOrder = template.VariableOrder.Trim();
                entity.IsActive = template.IsActive;
                entity.UpdatedOn = DateTime.UtcNow;
                if (isNew)
                    await context.EFAgencyMessageTemplates.AddAsync(entity, cancellationToken).ConfigureAwait(false);

                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            }).ConfigureAwait(false);

            return null;
        }

        /// <inheritdoc />
        public Task SetTemplateActiveAsync(int templateId, bool isActive, CancellationToken cancellationToken)
        {
            return ExecuteWriteAsync(async context =>
            {
                var entity = await context.EFAgencyMessageTemplates
                    .FirstOrDefaultAsync(row => row.AgencyMessageTemplateId == templateId, cancellationToken)
                    .ConfigureAwait(false);
                if (entity == null)
                    return false;

                entity.IsActive = isActive;
                entity.UpdatedOn = DateTime.UtcNow;
                await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            });
        }

        /// <summary>
        /// Sends the settings-test email with the saved SMTP row.
        /// </summary>
        public async Task<MessageSendResult> SendTestEmailAsync(string to, CancellationToken cancellationToken)
        {
            var entity = await ExecuteReadAsync(context => LoadAsync(context, cancellationToken)).ConfigureAwait(false);
            if (entity == null)
                return MessageSendResult.Failed(Constants.CommunicationMessages.EmailNotConfigured);

            return await _emailSender.SendAsync(
                entity,
                to,
                Constants.CommunicationMessages.SettingsTestEmailSubject,
                Constants.CommunicationMessages.SettingsTestEmailBody,
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Sends the settings-test SMS with the saved SMS row.
        /// </summary>
        public Task<MessageSendResult> SendTestSmsAsync(string toPhone, CancellationToken cancellationToken)
            => SendTestSmsAsync(toPhone, null, cancellationToken);

        /// <inheritdoc />
        public async Task<MessageSendResult> SendTestSmsAsync(string toPhone, string? occasion, CancellationToken cancellationToken)
        {
            var entity = await ExecuteReadAsync(context => LoadAsync(context, cancellationToken)).ConfigureAwait(false);
            if (entity == null)
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsNotConfigured);

            var providerKey = string.IsNullOrWhiteSpace(entity.SmsProviderKey)
                ? Constants.CommunicationSettings.GenericProviderKey
                : entity.SmsProviderKey;
            if (string.Equals(providerKey, Constants.CommunicationSettings.GenericProviderKey, StringComparison.OrdinalIgnoreCase))
            {
                return await _textMessageSender.SendAsync(
                    entity,
                    toPhone,
                    Constants.CommunicationMessages.SettingsTestSmsBody,
                    cancellationToken).ConfigureAwait(false);
            }

            if (!Enum.TryParse(occasion, ignoreCase: false, out NotificationOccasion parsedOccasion) || !Enum.IsDefined(parsedOccasion))
                return MessageSendResult.Failed(Constants.CommunicationMessages.ProviderTemplateRequired);

            var template = await ExecuteReadAsync(context => LoadActiveTemplateAsync(context, "Sms", parsedOccasion.ToString(), cancellationToken))
                .ConfigureAwait(false);
            var rendered = _templateRenderer.Render(
                template,
                NotificationChannel.Sms,
                parsedOccasion,
                new MessageTemplateData { FirstName = "Customer", PolicyNumber = "TEST", DueDate = DateOnly.FromDateTime(DateTime.UtcNow) });
            if (string.IsNullOrWhiteSpace(rendered.ProviderTemplateId))
                return MessageSendResult.Failed(Constants.CommunicationMessages.ProviderTemplateRequired);

            var resolved = _registry.Resolve(providerKey, NotificationChannel.Sms);
            if (!resolved.Success || resolved.Provider == null)
                return MessageSendResult.Failed(resolved.ErrorMessage);

            Dictionary<string, string> config;
            try
            {
                config = ProviderConfigProtector.BuildSendConfig(entity, NotificationChannel.Sms);
            }
            catch (Exception ex) when (ProviderConfigProtector.IsDecryptFailure(ex))
            {
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsSendFailed);
            }

            var result = await resolved.Provider.SendAsync(
                new ProviderSendRequest
                {
                    Channel = NotificationChannel.Sms,
                    Recipient = toPhone,
                    SenderId = entity.SmsSenderId ?? string.Empty,
                    TemplateKey = parsedOccasion.ToString(),
                    ProviderTemplateId = rendered.ProviderTemplateId,
                    RenderedText = rendered.RenderedText,
                    OrderedVariables = rendered.OrderedVariables,
                    ProviderConfig = config
                },
                cancellationToken).ConfigureAwait(false);

            return result.Success
                ? MessageSendResult.Succeeded(providerKey, result.ProviderMessageId)
                : MessageSendResult.Failed(result.SafeErrorMessage);
        }

        /// <inheritdoc />
        public async Task<MessageSendResult> SendTestWhatsAppAsync(string toPhone, string occasion, CancellationToken cancellationToken)
        {
            var entity = await ExecuteReadAsync(context => LoadAsync(context, cancellationToken)).ConfigureAwait(false);
            if (entity == null)
                return MessageSendResult.Failed(Constants.CommunicationMessages.WhatsAppNotConfigured);

            if (!Enum.TryParse(occasion, ignoreCase: false, out NotificationOccasion parsedOccasion) || !Enum.IsDefined(parsedOccasion))
                return MessageSendResult.Failed(Constants.CommunicationMessages.WhatsAppTemplateMissing);

            var template = await ExecuteReadAsync(context => LoadActiveTemplateAsync(context, "WhatsApp", parsedOccasion.ToString(), cancellationToken))
                .ConfigureAwait(false);
            var rendered = _templateRenderer.Render(
                template,
                NotificationChannel.WhatsApp,
                parsedOccasion,
                new MessageTemplateData { FirstName = "Customer", PolicyNumber = "TEST", DueDate = DateOnly.FromDateTime(DateTime.UtcNow) });
            if (!rendered.Success)
                return MessageSendResult.Failed(rendered.ErrorMessage);

            return await _whatsAppMessageSender.SendAsync(
                entity,
                toPhone,
                rendered.RenderedText,
                rendered.ProviderTemplateId,
                rendered.OrderedVariables,
                cancellationToken).ConfigureAwait(false);
        }

        #endregion

        #region Private Helpers

        /// <summary>Loads the single settings row without tracking.</summary>
        private static Task<AgencyCommunicationSettingsEntity?> LoadAsync(EfdbContext context, CancellationToken cancellationToken)
        {
            return context.EFAgencyCommunicationSettings
                .AsNoTracking()
                .OrderBy(row => row.AgencyCommunicationSettingsId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <summary>Loads the single settings row for an update.</summary>
        private static Task<AgencyCommunicationSettingsEntity?> LoadTrackedAsync(EfdbContext context, CancellationToken cancellationToken)
        {
            return context.EFAgencyCommunicationSettings
                .OrderBy(row => row.AgencyCommunicationSettingsId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        private static async Task<IReadOnlyList<AgencyMessageTemplateDto>> LoadTemplatesAsync(
            EfdbContext context,
            CancellationToken cancellationToken)
        {
            var rows = await context.EFAgencyMessageTemplates.AsNoTracking()
                .OrderBy(row => row.Channel)
                .ThenBy(row => row.Occasion)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return rows.Select(row => new AgencyMessageTemplateDto
            {
                AgencyMessageTemplateId = row.AgencyMessageTemplateId,
                Channel = row.Channel,
                Occasion = row.Occasion,
                ProviderTemplateId = row.ProviderTemplateId,
                BodyText = row.BodyText,
                VariableOrder = row.VariableOrder,
                IsActive = row.IsActive
            }).ToList();
        }

        private static Task<AgencyMessageTemplateEntity?> LoadActiveTemplateAsync(
            EfdbContext context,
            string channel,
            string occasion,
            CancellationToken cancellationToken)
        {
            return context.EFAgencyMessageTemplates.AsNoTracking()
                .FirstOrDefaultAsync(row => row.IsActive && row.Channel == channel && row.Occasion == occasion, cancellationToken);
        }

        private static AgencyCommunicationSettingsEntity NewSettingsRow()
            => new()
            {
                CreatedOn = DateTime.UtcNow,
                SmsProviderKey = Constants.CommunicationSettings.GenericProviderKey
            };

        private (Dictionary<string, string> PublicFields, HashSet<string> SavedSecrets) ReadPublicFields(
            string? cipherText,
            string? providerKey,
            NotificationChannel channel)
        {
            var publicFields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var savedSecrets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> stored;
            try
            {
                stored = ProviderConfigProtector.Unprotect(cipherText);
            }
            catch (Exception ex) when (ProviderConfigProtector.IsDecryptFailure(ex))
            {
                return (publicFields, savedSecrets);
            }

            var resolved = _registry.Resolve(providerKey, channel);
            var descriptors = resolved.Provider?.ConfigFields ?? [];
            foreach (var field in descriptors)
            {
                if (!stored.TryGetValue(field.Name, out var value) || string.IsNullOrEmpty(value))
                    continue;

                if (field.IsSecret)
                    savedSecrets.Add(field.Name);
                else
                    publicFields[field.Name] = value;
            }

            return (publicFields, savedSecrets);
        }

        private string? MergeProtectedConfig(
            string? existingCipher,
            Dictionary<string, string>? posted,
            string? providerKey,
            NotificationChannel channel)
        {
            Dictionary<string, string> stored;
            try
            {
                stored = ProviderConfigProtector.Unprotect(existingCipher);
            }
            catch (Exception ex) when (ProviderConfigProtector.IsDecryptFailure(ex))
            {
                stored = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            var resolved = _registry.Resolve(providerKey, channel);
            var descriptors = resolved.Provider?.ConfigFields ?? [];
            posted ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in descriptors)
            {
                posted.TryGetValue(field.Name, out var postedValue);
                if (field.IsSecret)
                {
                    if (!string.IsNullOrWhiteSpace(postedValue))
                        stored[field.Name] = postedValue;
                    continue;
                }

                stored[field.Name] = postedValue?.Trim() ?? string.Empty;
            }

            return ProviderConfigProtector.Protect(stored);
        }

        private static bool IsKnownChannel(string? channel)
            => string.Equals(channel, "Sms", StringComparison.Ordinal)
                || string.Equals(channel, "WhatsApp", StringComparison.Ordinal);

        private static bool IsKnownOccasion(string? occasion)
            => string.Equals(occasion, "Due", StringComparison.Ordinal)
                || string.Equals(occasion, "Birthday", StringComparison.Ordinal)
                || string.Equals(occasion, "Anniversary", StringComparison.Ordinal);

        #endregion
    }
}
