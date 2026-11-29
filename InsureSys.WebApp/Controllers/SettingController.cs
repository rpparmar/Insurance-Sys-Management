using System.ComponentModel.DataAnnotations;
using Insurancesys.web.Models;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Settings for the agency email and SMS gateway. Customer reminders are not sent from this page.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = "SuperAdmin,AgencyAdmin")]
public class SettingController : Controller
{
    #region Fields & Constants

    private readonly IAgencyCommunicationSettingsService _settingsService;

    #endregion

    #region Constructor

    /// <summary>Creates the controller.</summary>
    public SettingController(IAgencyCommunicationSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    #endregion

    #region Public API Endpoints

    /// <summary>
    /// Renders the Settings page. An agency admin sees the saved gateway with secrets left blank.
    /// A super admin sees an empty page and no tenant database is opened.
    /// </summary>
    [HttpGet]
    [Route("Settings")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!CanUseTenantStore())
            return View(new SettingsViewModel());

        var settings = await _settingsService.GetAsync(cancellationToken);
        return View(ToViewModel(settings));
    }

    /// <summary>Saves SMTP fields for the signed-in agency. A blank password keeps the stored password.</summary>
    [Authorize(
        AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
        Roles = "AgencyAdmin")]
    [HttpPost("Settings/SaveEmailSettings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveEmailSettings(EmailSettingsViewModel emailSettings, CancellationToken cancellationToken)
    {
        if (!CanUseTenantStore())
            return Forbid();

        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = FieldErrors() });

        await _settingsService.SaveEmailAsync(ToEmailDto(emailSettings), cancellationToken);
        return Json(new { success = true, message = Constants.CommunicationMessages.EmailSettingsSaved });
    }

    /// <summary>Saves SMS fields for the signed-in agency. A blank API key keeps the stored key.</summary>
    [Authorize(
        AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
        Roles = "AgencyAdmin")]
    [HttpPost("Settings/SaveSmsSettings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSmsSettings(SmsSettingsViewModel smsSettings, CancellationToken cancellationToken)
    {
        if (!CanUseTenantStore())
            return Forbid();

        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = FirstModelError() });

        await _settingsService.SaveSmsAsync(ToSmsDto(smsSettings), cancellationToken);
        return Json(new { success = true, message = Constants.CommunicationMessages.SmsSettingsSaved });
    }

    /// <summary>Sends one settings-test email to the posted recipient using the saved SMTP settings.</summary>
    [Authorize(
        AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
        Roles = "AgencyAdmin")]
    [HttpPost("Settings/SendTestEmail")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTestEmail(
        [Required(ErrorMessage = "Enter a recipient email address")]
        [EmailAddress(ErrorMessage = "Enter a valid recipient email address")]
        [StringLength(256)]
        string testRecipientEmail,
        CancellationToken cancellationToken)
    {
        if (!CanUseTenantStore())
            return Forbid();

        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = FieldErrors() });

        var result = await _settingsService.SendTestEmailAsync(testRecipientEmail, cancellationToken);
        return Json(new
        {
            success = result.Success,
            message = result.Success
                ? Constants.CommunicationMessages.SettingsTestEmailSent
                : result.ErrorMessage
        });
    }

    /// <summary>Sends one settings-test SMS to the posted phone number using the saved SMS settings.</summary>
    [Authorize(
        AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
        Roles = "AgencyAdmin")]
    [HttpPost("Settings/SendTestSms")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTestSms(
        [Required(ErrorMessage = "Enter a recipient phone number")]
        [Phone(ErrorMessage = "Enter a valid recipient phone number")]
        [StringLength(32)]
        string testRecipientPhone,
        CancellationToken cancellationToken)
    {
        if (!CanUseTenantStore())
            return Forbid();

        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = FirstModelError() });

        var result = await _settingsService.SendTestSmsAsync(testRecipientPhone, cancellationToken);
        return Json(new
        {
            success = result.Success,
            message = result.Success
                ? Constants.CommunicationMessages.SettingsTestSmsSent
                : result.ErrorMessage
        });
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Tenant storage is available only to an agency admin who has an agency id.
    /// Super admin has no agency id and must not resolve a tenant connection.
    /// </summary>
    private bool CanUseTenantStore()
    {
        if (User.Identity?.IsAuthenticated != true || !User.IsInRole("AgencyAdmin"))
            return false;

        var agencyId = User.FindFirst("AgencyId")?.Value;
        return int.TryParse(agencyId, out var parsedAgencyId) && parsedAgencyId > 0;
    }

    /// <summary>Copies saved fields onto the page model and leaves both secret inputs empty.</summary>
    private static SettingsViewModel ToViewModel(AgencyCommunicationSettingsDto settings)
    {
        return new SettingsViewModel
        {
            EmailSettings = new EmailSettingsViewModel
            {
                SmtpHost = settings.Email.SmtpHost,
                SmtpPort = settings.Email.SmtpPort,
                UserName = settings.Email.UserName,
                Password = string.Empty,
                ConnectionTimeoutSeconds = settings.Email.ConnectionTimeoutSeconds,
                Domain = settings.Email.Domain,
                UseSsl = settings.Email.UseSsl,
                SendAsAddress = settings.Email.SendAsAddress,
                ReportingEmailAddress = settings.Email.ReportingEmailAddress
            }
        };
    }

    /// <summary>Maps the posted SMTP form onto the save DTO. The password is not written back to the page.</summary>
    private static AgencyEmailSettingsDto ToEmailDto(EmailSettingsViewModel emailSettings)
    {
        return new AgencyEmailSettingsDto
        {
            SmtpHost = emailSettings.SmtpHost ?? string.Empty,
            SmtpPort = emailSettings.SmtpPort,
            UserName = emailSettings.UserName ?? string.Empty,
            Password = emailSettings.Password ?? string.Empty,
            ConnectionTimeoutSeconds = emailSettings.ConnectionTimeoutSeconds,
            Domain = emailSettings.Domain ?? string.Empty,
            UseSsl = emailSettings.UseSsl,
            SendAsAddress = emailSettings.SendAsAddress ?? string.Empty,
            ReportingEmailAddress = emailSettings.ReportingEmailAddress ?? string.Empty
        };
    }

    /// <summary>Maps the posted SMS form onto the save DTO. The API key is not written back to the page.</summary>
    private static AgencySmsSettingsDto ToSmsDto(SmsSettingsViewModel smsSettings)
    {
        return new AgencySmsSettingsDto
        {
            SmsEnabled = smsSettings.SmsEnabled,
            SmsGatewayUrl = smsSettings.SmsGatewayUrl,
            SmsSenderId = smsSettings.SmsSenderId,
            ApiKey = smsSettings.ApiKey
        };
    }

    /// <summary>
    /// Field messages keyed by the input name so the page validator can show them beside the control.
    /// </summary>
    private Dictionary<string, string> FieldErrors()
    {
        var errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in ModelState)
        {
            var message = entry.Value?.Errors
                .Select(error => error.ErrorMessage)
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));
            if (string.IsNullOrWhiteSpace(message))
                continue;

            errors[ToInputName(entry.Key)] = message;
        }

        return errors;
    }

    /// <summary>Matches a model-state key to the name attribute rendered on the form.</summary>
    private static string ToInputName(string modelStateKey)
    {
        const string emailPrefix = "emailSettings.";
        if (modelStateKey.StartsWith(emailPrefix, StringComparison.OrdinalIgnoreCase))
            return "EmailSettings." + modelStateKey[emailPrefix.Length..];

        if (modelStateKey.Equals("testRecipientEmail", StringComparison.OrdinalIgnoreCase))
            return "TestRecipientEmail";

        return modelStateKey;
    }

    /// <summary>First validation message for an AJAX response that stays on the page.</summary>
    private string FirstModelError()
    {
        return ModelState.Values
            .SelectMany(entry => entry.Errors)
            .Select(error => error.ErrorMessage)
            .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message))
            ?? Constants.ErrorMessages.MsgInsertFailure;
    }

    #endregion
}
