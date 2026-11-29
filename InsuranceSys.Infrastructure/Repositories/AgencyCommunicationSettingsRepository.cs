using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Entities;
using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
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

        #endregion

        #region Constructor

        /// <summary>
        /// Creates the repository for the current request's tenant database.
        /// </summary>
        public AgencyCommunicationSettingsRepository(
            IEFdbContextProvider contextProvider,
            IEmailSender emailSender,
            ITextMessageSender textMessageSender) : base(contextProvider)
        {
            _emailSender = emailSender;
            _textMessageSender = textMessageSender;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns the saved row with both secrets cleared, or an empty model when no row exists.
        /// </summary>
        public async Task<AgencyCommunicationSettingsDto> GetAsync(CancellationToken cancellationToken)
        {
            var entity = await ExecuteReadAsync(context => LoadAsync(context, cancellationToken)).ConfigureAwait(false);
            if (entity == null)
                return new AgencyCommunicationSettingsDto();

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
                    SmsGatewayUrl = entity.SmsGatewayUrl,
                    SmsSenderId = entity.SmsSenderId,
                    ApiKey = string.Empty
                }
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
                entity ??= new AgencyCommunicationSettingsEntity
                {
                    CreatedOn = DateTime.UtcNow
                };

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
                entity ??= new AgencyCommunicationSettingsEntity
                {
                    CreatedOn = DateTime.UtcNow
                };

                entity.SmsEnabled = sms.SmsEnabled;
                entity.SmsGatewayUrl = sms.SmsGatewayUrl?.Trim() ?? string.Empty;
                entity.SmsSenderId = sms.SmsSenderId?.Trim() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(sms.ApiKey))
                    entity.SmsApiKeyProtected = Cryptography.EncryptUtf16(sms.ApiKey);

                entity.UpdatedOn = DateTime.UtcNow;
                if (isNew)
                    await context.EFAgencyCommunicationSettings.AddAsync(entity, cancellationToken).ConfigureAwait(false);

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
        public async Task<MessageSendResult> SendTestSmsAsync(string toPhone, CancellationToken cancellationToken)
        {
            var entity = await ExecuteReadAsync(context => LoadAsync(context, cancellationToken)).ConfigureAwait(false);
            if (entity == null)
                return MessageSendResult.Failed(Constants.CommunicationMessages.SmsNotConfigured);

            return await _textMessageSender.SendAsync(
                entity,
                toPhone,
                Constants.CommunicationMessages.SettingsTestSmsBody,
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

        #endregion
    }
}
