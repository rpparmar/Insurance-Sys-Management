using System.Text;
using Insurancesys.web.Helper;
using InsuranceSys.Application;
using InsuranceSys.Application.Constants;
using InsuranceSys.Application.Interface;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Insurancesys.web.Controllers;

/// <summary>
/// Temporary Development-only round trip for the object-storage engine.
/// Removed when document management is added.
/// </summary>
[Authorize(
    AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme,
    Roles = "AgencyAdmin")]
public class StorageDiagnosticsController : Controller
{
    #region Fields & Constants

    private readonly IWebHostEnvironment _environment;
    private readonly IFileStorageService _fileStorage;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ObjectStorageOptions _options;
    private readonly ILogger<StorageDiagnosticsController> _logger;

    #endregion

    #region Constructor

    /// <summary>Creates the diagnostics controller.</summary>
    public StorageDiagnosticsController(
        IWebHostEnvironment environment,
        IFileStorageService fileStorage,
        IHttpClientFactory httpClientFactory,
        IOptions<ObjectStorageOptions> options,
        ILogger<StorageDiagnosticsController> logger)
    {
        _environment = environment;
        _fileStorage = fileStorage;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    #endregion

    #region Public API Endpoints

    /// <summary>
    /// Uploads a small text object, checks existence, downloads through a pre-signed URL, compares bytes, and deletes unless keep is true.
    /// Inert outside Development.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Check([FromQuery] bool keep, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var agencyId = User.GetAgencyId();
        if (agencyId is null or <= 0)
        {
            return Json(BuildResult(
                false,
                [new StorageDiagnosticsStep("agency", false, "The signed-in user has no agency id.")]));
        }

        var objectKey = $"{ObjectStorageConstants.DiagnosticsKeyPrefix}{agencyId.Value}/{Guid.NewGuid():N}.txt";
        var payloadText = $"InsureSys storage diagnostics {Guid.NewGuid():N}";
        var payloadBytes = Encoding.UTF8.GetBytes(payloadText);
        var steps = new List<StorageDiagnosticsStep>();
        string? downloadUrl = null;
        int? expirySeconds = null;
        var uploaded = false;

        try
        {
            await using (var uploadStream = new MemoryStream(payloadBytes, writable: false))
            {
                var stored = await _fileStorage.UploadAsync(objectKey, uploadStream, "text/plain", cancellationToken);
                uploaded = true;
                var uploadPassed = stored.SizeBytes == payloadBytes.Length;
                steps.Add(new StorageDiagnosticsStep(
                    "upload",
                    uploadPassed,
                    uploadPassed ? "Uploaded the diagnostics object." : "Uploaded size did not match the payload."));
            }

            var exists = await _fileStorage.ExistsAsync(objectKey, cancellationToken);
            steps.Add(new StorageDiagnosticsStep(
                "exists",
                exists,
                exists ? "The diagnostics object exists." : "The diagnostics object was not found."));

            var lifetime = TimeSpan.FromMinutes(_options.PresignedUrlMinutes);
            downloadUrl = await _fileStorage.CreateDownloadUrlAsync(
                objectKey,
                "diagnostics.txt",
                inline: true,
                lifetime,
                cancellationToken);
            expirySeconds = (int)lifetime.TotalSeconds;
            steps.Add(new StorageDiagnosticsStep(
                "presign",
                !string.IsNullOrWhiteSpace(downloadUrl),
                "Created a pre-signed download URL."));

            var downloadPassed = false;
            var downloadMessage = "The pre-signed download failed.";
            if (!string.IsNullOrWhiteSpace(downloadUrl))
            {
                var client = _httpClientFactory.CreateClient();
                using var response = await client.GetAsync(downloadUrl, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    var downloaded = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                    downloadPassed = downloaded.AsSpan().SequenceEqual(payloadBytes);
                    downloadMessage = downloadPassed
                        ? "Downloaded bytes matched the payload."
                        : "Downloaded bytes did not match the payload.";
                }
                else
                {
                    downloadMessage = "The pre-signed download was rejected.";
                }
            }

            steps.Add(new StorageDiagnosticsStep("download", downloadPassed, downloadMessage));

            if (!keep)
            {
                await _fileStorage.DeleteAsync(objectKey, cancellationToken);
                var deleted = !await _fileStorage.ExistsAsync(objectKey, cancellationToken);
                steps.Add(new StorageDiagnosticsStep(
                    "delete",
                    deleted,
                    deleted ? "Deleted the diagnostics object." : "The diagnostics object was still present after delete."));
                downloadUrl = null;
                expirySeconds = null;
            }
            else
            {
                steps.Add(new StorageDiagnosticsStep("delete", true, "Delete skipped because keep is true."));
            }
        }
        catch (Exception ex) when (ex is StorageException or HttpRequestException or IOException)
        {
            _logger.LogError(ex, "Storage diagnostics round trip failed.");
            steps.Add(new StorageDiagnosticsStep("roundtrip", false, "The storage round trip failed."));
            if (uploaded && !keep)
            {
                try
                {
                    await _fileStorage.DeleteAsync(objectKey, cancellationToken);
                }
                catch (StorageException cleanupEx)
                {
                    _logger.LogError(cleanupEx, "Storage diagnostics cleanup after failure did not complete.");
                }
            }
        }

        var success = steps.Count > 0 && steps.TrueForAll(step => step.Passed);
        return Json(BuildResult(success, steps, keep ? downloadUrl : null, keep ? expirySeconds : null));
    }

    /// <summary>
    /// Deletes one diagnostics object. Rejects any key that does not start with diagnostics/.
    /// Inert outside Development.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cleanup([FromForm] string? key, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        if (string.IsNullOrWhiteSpace(key) || !key.StartsWith(ObjectStorageConstants.DiagnosticsKeyPrefix, StringComparison.Ordinal))
            return BadRequest(new { success = false, message = "Only diagnostics keys can be cleaned up." });

        if (key.Contains("..", StringComparison.Ordinal) || key.Contains('\\', StringComparison.Ordinal))
            return BadRequest(new { success = false, message = "Only diagnostics keys can be cleaned up." });

        try
        {
            await _fileStorage.DeleteAsync(key, cancellationToken);
            return Json(new { success = true, message = "Diagnostics object deleted." });
        }
        catch (StorageException ex)
        {
            _logger.LogError(ex, "Storage diagnostics cleanup failed.");
            return Json(new { success = false, message = "Cleanup failed." });
        }
    }

    #endregion

    #region Private Helpers

    private object BuildResult(
        bool success,
        IReadOnlyList<StorageDiagnosticsStep> steps,
        string? downloadUrl = null,
        int? expirySeconds = null)
    {
        if (downloadUrl == null)
        {
            return new
            {
                success,
                bucketName = _options.BucketName,
                steps
            };
        }

        return new
        {
            success,
            bucketName = _options.BucketName,
            steps,
            downloadUrl,
            expirySeconds
        };
    }

    /// <summary>One diagnostics step in the Check JSON payload.</summary>
    /// <param name="Name">Step name.</param>
    /// <param name="Passed">True when the step succeeded.</param>
    /// <param name="Message">Short status text.</param>
    private sealed record StorageDiagnosticsStep(string Name, bool Passed, string Message);

    #endregion
}
