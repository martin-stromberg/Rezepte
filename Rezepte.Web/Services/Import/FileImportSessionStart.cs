using Microsoft.AspNetCore.Components.Forms;

namespace Rezepte.Web.Services.Import;

/// <summary>
/// Starts an interactive file import after validating the user precondition and opens the
/// browser upload stream only after that validation has succeeded.
/// </summary>
internal static class FileImportSessionStart
{
    private const long MaxUploadBytes = 1024L * 1024L * 500L;

    /// <summary>
    /// Starts an import session for the selected browser file.
    /// </summary>
    /// <param name="file">The selected browser file.</param>
    /// <param name="cookbookId">The optional target cookbook identifier.</param>
    /// <param name="userId">The authenticated user identifier.</param>
    /// <param name="importSessions">The import session service.</param>
    /// <param name="importStarting">Callback invoked after validation immediately before the upload stream is opened.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The import session start result.</returns>
    internal static async Task<ImportSessionStartResult> StartAsync(
        IBrowserFile file,
        string? cookbookId,
        string? userId,
        IImportSessionService importSessions,
        Action? importStarting = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ImportSessionStartResult.UserMissing();
        }

        importStarting?.Invoke();
        await using var uploadStream = file.OpenReadStream(MaxUploadBytes, cancellationToken);
        return await importSessions.StartFromStreamAsync(uploadStream, file.Name, cookbookId, userId, cancellationToken);
    }
}
