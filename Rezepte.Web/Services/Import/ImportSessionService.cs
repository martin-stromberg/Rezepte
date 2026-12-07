namespace Rezepte.Web.Services.Import;

/// <summary>
/// Default implementation of <see cref="IImportSessionService"/>: validates the stream,
/// checks target cookbook ownership and delegates the session start to the
/// <see cref="ImportOrchestrator"/>.
/// </summary>
public sealed class ImportSessionService : IImportSessionService
{
    private readonly ICookbookService _cookbooks;
    private readonly ImportOrchestrator _orchestrator;
    private readonly ILogger<ImportSessionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ImportSessionService"/> class.
    /// </summary>
    /// <param name="cookbooks">The cookbooks parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="logger">The logger parameter.</param>
    public ImportSessionService(ICookbookService cookbooks, ImportOrchestrator orchestrator, ILogger<ImportSessionService> logger)
    {
        _cookbooks = cookbooks;
        _orchestrator = orchestrator;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ImportSessionStartResult> StartFromStreamAsync(Stream? stream, string fileName, string? targetCookbookId, string userId, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (stream is null)
        {
            return ImportSessionStartResult.NoFile();
        }

        // The target cookbook validation runs before any byte is read from the stream: the
        // precondition does not depend on the content and must not pay the memory and I/O
        // cost of buffering a large non-seekable upload when it is guaranteed to fail.
        if (!string.IsNullOrWhiteSpace(targetCookbookId))
        {
            var cookbook = await _cookbooks.GetByIdAsync(userId, targetCookbookId, ct);
            if (cookbook is null)
            {
                return ImportSessionStartResult.CookbookNotFound();
            }
        }

        var contentStream = stream;
        if (!contentStream.CanSeek)
        {
            // Non-seekable streams are buffered exactly once so the emptiness check and the
            // orchestrator both work on a re-readable stream. The orchestrator copies the
            // content into memory either way, so this adds no new memory cost class.
            try
            {
                var buffered = new MemoryStream();
                await contentStream.CopyToAsync(buffered, ct).ConfigureAwait(false);
                buffered.Seek(0, SeekOrigin.Begin);
                contentStream = buffered;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to buffer a non-seekable upload stream for user {UserId}", userId);
                return ImportSessionStartResult.Failed(ex.Message);
            }
        }

        if (contentStream.Length == 0)
        {
            return ImportSessionStartResult.NoFile();
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = "import-from-stream";
        }

        try
        {
            if (contentStream.CanSeek)
            {
                contentStream.Seek(0, SeekOrigin.Begin);
            }

            var sessionId = await _orchestrator.StartImportAsync(contentStream, fileName, null, targetCookbookId, userId, ct).ConfigureAwait(false);
            return ImportSessionStartResult.Ok(sessionId);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start import session for user {UserId}", userId);
            return ImportSessionStartResult.Failed(ex.Message);
        }
    }
}
