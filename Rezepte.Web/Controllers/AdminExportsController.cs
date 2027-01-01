using System.IO;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Rezepte.Web.Services.BackgroundJobs;
using Rezepte.Web.Services.Export;

namespace Rezepte.Web.Controllers;

/// <summary>
/// Represents the admin exports controller class.
/// </summary>
[ApiController]
[Route("api/admin/exports")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
public class AdminExportsController : ApiControllerBase
{
    private readonly IExportService _exportService;
    private readonly IBackgroundJobQueue _jobQueue;
    private readonly ILogger<AdminExportsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminExportsController"/> class.
    /// </summary>
    /// <param name="exportService">The export service parameter.</param>
    /// <param name="jobQueue">The job queue parameter.</param>
    /// <param name="logger">The logger parameter.</param>
    public AdminExportsController(IExportService exportService, IBackgroundJobQueue jobQueue, ILogger<AdminExportsController> logger)
    {
        _exportService = exportService;
        _jobQueue = jobQueue;
        _logger = logger;
    }

    /// <summary>
    /// Admin-Export: Exportiert alle Daten (inkl. Benutzer).
    /// POST /api/admin/exports?includePdf=true
    /// Startet einen Hintergrundjob und liefert dessen Job-ID zurück.
    /// </summary>
    /// <param name="includeImages">The include images parameter.</param>
    /// <param name="includePdf">The include pdf parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result.</returns>
    [HttpPost]
    public async Task<IActionResult> ExportAll([FromQuery] bool includeImages = false, [FromQuery] bool includePdf = false, CancellationToken ct = default)
    {
        var adminId = GetUserId();
        if (string.IsNullOrEmpty(adminId))
            return Unauthorized();

        _logger.LogInformation("Admin {AdminId} queued full export includePdf={IncludePdf} includeImages={IncludeImages}", adminId, includePdf, includeImages);

        try
        {
            var payloadJson = new ExportJobPayload(includeImages, includePdf).ToJson();
            var jobId = await _jobQueue.EnqueueAsync("export:all", payloadJson, adminId, ct).ConfigureAwait(false);
            return Accepted(new
            {
                jobId,
                statusUrl = Url.ActionLink("GetJobStatus", "Jobs", new { id = jobId }),
                downloadUrl = Url.ActionLink("DownloadJobResult", "Jobs", new { id = jobId })
            });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Admin export failed (admin={AdminId})", adminId);
            return Problem(
                title: "Admin export failed",
                detail: "An internal error occurred while queuing the admin export.",
                statusCode: 500);
        }
    }

    /// <summary>
    /// Admin-Import: Stellt Daten aus einer ZIP-Datei wieder her.
    /// POST /api/admin/exports/restore
    /// </summary>
    /// <param name="file">The file parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result.</returns>
    [HttpPost("restore")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(1_500_000_000)] // 1.5 GB limit
    [RequestFormLimits(MultipartBodyLengthLimit = 1_500_000_000)]
    public async Task<IActionResult> Restore([FromForm(Name = "file")] IFormFile? file, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ProblemDetails { Title = "Missing file", Detail = "Form field 'file' is required." });
        }

        var adminId = GetUserId();
        if (string.IsNullOrEmpty(adminId)) return Unauthorized();

        try
        {
            var tempPath = Path.Combine(Path.GetTempPath(), $"rezepte-restore-{Guid.NewGuid()}.zip");
            try
            {
                using (var uploadStream = file.OpenReadStream())
                {
                    await using var tempFile = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
                    await uploadStream.CopyToAsync(tempFile, ct).ConfigureAwait(false);
                }

                await using (var zipFileStream = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true))
                {
                    await _exportService.RestoreFromZipAsync(zipFileStream, adminId, ct).ConfigureAwait(false);
                }

                _logger.LogInformation("Admin {AdminId} uploaded restore file ({Size} bytes) and restore completed.", adminId, file.Length);
                return Ok("Restore completed.");
            }
            finally
            {
                if (System.IO.File.Exists(tempPath)) System.IO.File.Delete(tempPath);
            }
        }
        catch (InvalidDataException ex)
        {
            _logger.LogWarning(ex, "Restore validation failed (admin={AdminId})", adminId);
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid restore archive",
                Detail = "The uploaded restore archive is invalid or could not be processed."
            });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Restore failed (admin={AdminId})", adminId);
            return Problem(
                title: "Restore failed",
                detail: "An internal error occurred while restoring the backup.",
                statusCode: 500);
        }
    }
}
