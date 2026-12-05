using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Domain
{
    public static class Constants
    {
        public static class SuccessMessages
        {
            public const string MsgUpdateSuccess = "Record updated successfully";
            public const string MsgInsertSuccess = "Record saved successfully";
            public const string MsgPasswordChanged = "Password changed successfully";
        }
        public static class ErrorMessages
        {
            public const string MsgUpdateFailure = "Record not updated,something went wrong";
            public const string MsgInsertFailure = "Record not saved,something went wrong";
            public const string MsgSpecializedTemplateInUse = "The {0} form is already assigned to '{1}'. Deactivate that type or choose a different form template.";
            public const string MsgCurrentPasswordIncorrect = "Current password is incorrect";
            public const string MsgPasswordChangeFailed = "Unable to update password. Please sign in again.";
            public const string MsgNewPasswordSameAsOld = "New password must be different from the current password";
        }

        /// <summary>
        /// Messages and labels for mapping a customer or a lead to an AgencyUsers.UserId.
        /// </summary>
        public static class SubUserMapping
        {
            /// <summary>Shown when a posted sub user is not an active sub user of this agency.</summary>
            public const string SelectFromAgency = "Select a sub user from this agency.";

            /// <summary>Appended when the stored sub user is inactive or deleted.</summary>
            public const string InactiveLabelSuffix = " (Inactive)";
        }

        /// <summary>
        /// Messages and limits for creating a customer directly from a lead.
        /// </summary>
        public static class LeadConversion
        {
            /// <summary>Shown when the lead id does not match a live lead.</summary>
            public const string LeadNotFound = "Lead not found.";

            /// <summary>Shown when a non-deleted customer is already linked to the lead.</summary>
            public const string AlreadyCustomer = "This lead is already a customer.";

            /// <summary>Shown after the customer row is created.</summary>
            public const string Converted = "Lead converted to a customer.";

            /// <summary>Shown when conversion cannot be completed.</summary>
            public const string Failed = "Conversion failed. Please try again.";

            /// <summary>Ten-digit mobile numbers accepted on CustomersInfo.Phone.</summary>
            public const string MobilePhonePattern = @"^[6-9][0-9]{9}$";

            /// <summary>CustomersInfo address line length. A longer lead address continues on the second line.</summary>
            public const int AddressLineLength = 250;
        }
        public static class AlertMessages
        {
            public const string MsgNoRecords = "No such record exists";
            public const string MsgActivateRecords = "Are you sure want to active this reord?";
            public const string MsgDeActivateRecords = "Are you sure want to inactive this record?";
        }
        public static class Common
        {
            public const int DefaultPageSize = 10;
        }
        /// <summary>
        /// Limits and header names for the agency email and SMS gateway.
        /// </summary>
        public static class CommunicationSettings
        {
            /// <summary>SMTP timeout used when the agency has not saved one.</summary>
            public const int DefaultEmailTimeoutSeconds = 30;

            /// <summary>HTTP timeout for one SMS gateway test call.</summary>
            public const int SmsHttpTimeoutSeconds = 30;

            /// <summary>Header that carries the decrypted SMS API key on the gateway POST.</summary>
            public const string SmsApiKeyHeaderName = "X-Api-Key";
        }

        /// <summary>
        /// Messages for agency gateway save and settings-test sends.
        /// </summary>
        public static class CommunicationMessages
        {
            /// <summary>Shown after SMTP fields are stored.</summary>
            public const string EmailSettingsSaved = "Email settings saved.";

            /// <summary>Shown after SMS fields are stored.</summary>
            public const string SmsSettingsSaved = "SMS settings saved.";

            /// <summary>Subject of the settings test email.</summary>
            public const string SettingsTestEmailSubject = "Settings test";

            /// <summary>Plain body of the settings test email.</summary>
            public const string SettingsTestEmailBody = "This is a settings test message from your agency email configuration.";

            /// <summary>Shown when the settings test email is accepted by the SMTP server.</summary>
            public const string SettingsTestEmailSent = "Test email sent.";

            /// <summary>Plain body of the settings test SMS.</summary>
            public const string SettingsTestSmsBody = "This is a settings test message from your agency SMS configuration.";

            /// <summary>Shown when the SMS gateway accepts the settings test.</summary>
            public const string SettingsTestSmsSent = "Test SMS sent.";

            /// <summary>Shown when saved SMTP settings cannot be used.</summary>
            public const string EmailNotConfigured = "Email is not configured.";

            /// <summary>Shown when the SMTP server rejects or cannot complete the test.</summary>
            public const string EmailSendFailed = "The test email could not be sent.";

            /// <summary>Shown when SMS is turned off or the gateway address is empty.</summary>
            public const string SmsNotConfigured = "SMS is not configured.";

            /// <summary>Shown when the gateway address is not an allowed public HTTPS URL.</summary>
            public const string SmsGatewayNotAllowed = "SMS gateway address is not allowed.";

            /// <summary>Shown when the SMS gateway rejects or cannot complete the test.</summary>
            public const string SmsSendFailed = "The test SMS could not be sent.";
        }

        public static class ScriptMessages
        {
            public const string MsgStatusChangeSuccess = "Status changed successfully";
            public const string MsgDeleteSuccess = "Deleted Successfully!";
            public const string MsgActivateRecords = "Are you sure want to active this reord?";
            public const string MsgDeActivateRecords = "Are you sure want to inactive this record?";
            public const string MsgDeleteConfirmation = "Are you sure want to delete this {0} permanently?";
            public const string MsgDeleteConscent = "You will not be able to revert this!";
            public const string CancelBtnTitle = "Cancel";
            public const string CancelBtnInnerText = "Yes, delete it!";
        }
    }

}
