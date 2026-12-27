using Insurancesys.web.Helper;
using InsuranceSys.Application;
using InsuranceSys.Application.DTO;
using InsuranceSys.Application.Interface;
using InsuranceSys.Domain;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Utility;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Lists, uploads, downloads, and removes customer and policy documents.
/// SuperAdmin and Agent receive Forbid. AgencyAdmin only.
/// </summary>
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
public sealed class DocumentsController : Controller
{
    #region Fields & Constants

    private readonly IDocumentService _documents;
    private readonly ObjectStorageOptions _storageOptions;
    private readonly DocumentOptions _documentOptions;

    #endregion

    #region Constructor

    /// <summary>Creates the documents controller for the current cookie session.</summary>
    public DocumentsController(
        IDocumentService documents,
        IOptions<ObjectStorageOptions> storageOptions,
        IOptions<DocumentOptions> documentOptions)
    {
        _documents = documents;
        _storageOptions = storageOptions.Value;
        _documentOptions = documentOptions.Value;
    }

    #endregion

    #region Public API Endpoints

    /// <summary>
    /// Returns the documents for a customer, or for one policy when <paramref name="policyToken"/> is set.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(string? customerToken, string? policyToken, CancellationToken cancellationToken)
    {
        var access = await ResolveActorAsync(cancellationToken).ConfigureAwait(false);
        if (access.Forbid)
            return Forbid();
        if (access.Actor == null)
            return Json(new { success = false, message = Constants.Documents.InvalidReference, documents = Array.Empty<DocumentFileDto>() });

        if (!TryDecryptId(customerToken, out var customerId))
            return Json(new { success = false, message = Constants.Documents.InvalidReference, documents = Array.Empty<DocumentFileDto>() });

        int? policyId = null;
        if (!string.IsNullOrWhiteSpace(policyToken))
        {
            if (!TryDecryptId(policyToken, out var decryptedPolicyId))
                return Json(new { success = false, message = Constants.Documents.InvalidReference, documents = Array.Empty<DocumentFileDto>() });
            policyId = decryptedPolicyId;
        }

        if (!await _documents.CanAccessCustomerAsync(access.Actor, customerId, cancellationToken).ConfigureAwait(false))
            return Forbid();

        var documents = await _documents.ListAsync(access.Actor, customerId, policyId, cancellationToken).ConfigureAwait(false);
        return Json(new { success = true, documents });
    }

    /// <summary>
    /// Uploads one or more documents. Each file reports its own result.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
    public async Task<IActionResult> Upload(CancellationToken cancellationToken)
    {
        ApplyRequestBodyLimit();

        var access = await ResolveActorAsync(cancellationToken).ConfigureAwait(false);
        if (access.Forbid)
            return Forbid();
        if (access.Actor == null)
            return Json(new { success = false, message = Constants.Documents.InvalidReference, files = Array.Empty<DocumentUploadItemResult>() });

        var customerToken = Request.Form["customerToken"].ToString();
        var policyToken = Request.Form["policyToken"].ToString();
        if (!TryDecryptId(customerToken, out var customerId))
            return Json(new { success = false, message = Constants.Documents.InvalidReference, files = Array.Empty<DocumentUploadItemResult>() });

        int? policyId = null;
        if (!string.IsNullOrWhiteSpace(policyToken))
        {
            if (!TryDecryptId(policyToken, out var decryptedPolicyId))
                return Json(new { success = false, message = Constants.Documents.InvalidReference, files = Array.Empty<DocumentUploadItemResult>() });
            policyId = decryptedPolicyId;
        }

        if (!await _documents.CanAccessCustomerAsync(access.Actor, customerId, cancellationToken).ConfigureAwait(false))
            return Forbid();

        var files = await ReadUploadItemsAsync(cancellationToken).ConfigureAwait(false);
        var result = await _documents.UploadAsync(access.Actor, customerId, policyId, files, cancellationToken).ConfigureAwait(false);
        return Json(result);
    }

    /// <summary>
    /// Authorizes the caller, then returns the file. Download stays on this site so the page loader can clear.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Download(string? token, bool inline = false, CancellationToken cancellationToken = default)
    {
        var access = await ResolveActorAsync(cancellationToken).ConfigureAwait(false);
        if (access.Forbid)
            return Forbid();
        if (access.Actor == null || !TryDecryptId(token, out var documentFileId))
            return BadRequest(Constants.Documents.InvalidReference);

        if (inline)
        {
            var view = await _documents.CreateDownloadAsync(access.Actor, documentFileId, inline: true, cancellationToken)
                .ConfigureAwait(false);
            if (!view.Success || string.IsNullOrWhiteSpace(view.Url))
            {
                if (string.Equals(view.Message, Constants.Documents.NotFound, StringComparison.Ordinal))
                    return Forbid();

                return BadRequest(view.Message);
            }

            if (!IsEngineDownloadUrl(view.Url))
                return BadRequest(Constants.Documents.StorageUnavailable);

            return Redirect(view.Url);
        }

        var download = await _documents.OpenDownloadAsync(access.Actor, documentFileId, cancellationToken)
            .ConfigureAwait(false);
        if (!download.Success || download.Content == null)
        {
            if (string.Equals(download.Message, Constants.Documents.NotFound, StringComparison.Ordinal))
                return Forbid();

            return BadRequest(download.Message);
        }

        return File(download.Content, download.ContentType, download.FileName);
    }

    /// <summary>
    /// Soft-deletes one document the caller may access.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string? token, CancellationToken cancellationToken)
    {
        var access = await ResolveActorAsync(cancellationToken).ConfigureAwait(false);
        if (access.Forbid)
            return Forbid();
        if (access.Actor == null || !TryDecryptId(token, out var documentFileId))
            return Json(new { success = false, message = Constants.Documents.InvalidReference });

        var deleted = await _documents.DeleteAsync(access.Actor, documentFileId, cancellationToken).ConfigureAwait(false);
        if (!deleted.Success && string.Equals(deleted.Message, Constants.Documents.NotFound, StringComparison.Ordinal))
            return Forbid();

        return Json(new { success = deleted.Success, message = deleted.Message });
    }

    #endregion

    #region Private Helpers

    private async Task<(bool Forbid, DocumentActor? Actor)> ResolveActorAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.Equals(User.GetRoleName(), nameof(Roles.SuperAdmin), StringComparison.Ordinal)
            || User.GetAgencyId() is not int agencyId)
        {
            return (true, null);
        }

        if (User.GetCreatorAgencyUserId() is not int userId)
            return (true, null);

        var isAgencyAdmin = string.Equals(User.GetRoleName(), nameof(Roles.AgencyAdmin), StringComparison.Ordinal);
        if (!isAgencyAdmin)
            return (true, null);

        await Task.CompletedTask.ConfigureAwait(false);
        return (false, new DocumentActor
        {
            AgencyId = agencyId,
            UserId = userId,
            IsAgencyAdmin = true,
            IsAgent = false
        });
    }

    private async Task<List<DocumentUploadItem>> ReadUploadItemsAsync(CancellationToken cancellationToken)
    {
        var items = new List<DocumentUploadItem>();
        var files = Request.Form.Files;
        for (var index = 0; index < files.Count; index++)
        {
            var posted = files[index];
            var typeCode = Request.Form[$"documentTypeCode[{index}]"].ToString();
            if (string.IsNullOrWhiteSpace(typeCode))
                typeCode = Request.Form["documentTypeCode"].ElementAtOrDefault(index) ?? string.Empty;

            var displayName = Request.Form[$"displayName[{index}]"].ToString();
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = Request.Form["displayName"].ElementAtOrDefault(index);

            var buffer = new MemoryStream();
            await posted.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            buffer.Position = 0;

            items.Add(new DocumentUploadItem
            {
                DocumentTypeCode = typeCode,
                DisplayName = displayName,
                OriginalFileName = posted.FileName,
                Length = posted.Length,
                Content = buffer
            });
        }

        return items;
    }

    private void ApplyRequestBodyLimit()
    {
        var feature = HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (feature == null || feature.IsReadOnly)
            return;

        var limit = (_documentOptions.MaxFilesPerRequest * _storageOptions.MaxUploadBytes)
            + Constants.Documents.RequestBodyOverheadBytes;
        feature.MaxRequestBodySize = limit;
    }

    private bool IsEngineDownloadUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;

        var expectedHost = _storageOptions.EndpointHost;
        return !string.IsNullOrWhiteSpace(expectedHost)
            && string.Equals(uri.Host, expectedHost, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryDecryptId(string? token, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            var plain = Cryptography.DecryptUtf16(token);
            return int.TryParse(plain, out id) && id > 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    #endregion
}
