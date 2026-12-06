namespace Rezepte.Web.Services.Import;

/// <summary>
/// Starts interactive import sessions from an in-process stream. Shared by the API
/// endpoints and the interactive create-recipe dialog so the dialog does not need an
/// HTTP self-call through the public base address for the upload start.
/// </summary>
public interface IImportSessionService
{
    /// <summary>
    /// Validates the input stream and target cookbook ownership and starts a new import
    /// session through the <see cref="ImportOrchestrator"/>.
    /// </summary>
    /// <param name="stream">The uploaded content stream. Null or empty streams are rejected
    /// with <see cref="ImportSessionStartError.NoFile"/>; non-seekable streams are buffered
    /// exactly once for the emptiness check.</param>
    /// <param name="fileName">The original file name; a fallback is used when blank.</param>
    /// <param name="targetCookbookId">Optional target cookbook the imported recipes belong to.</param>
    /// <param name="userId">Identifier of the user starting the import. Must not be null,
    /// empty or whitespace; the ownership precondition is enforced by the service.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The start result with either a session id or a failure kind.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="userId"/> is null, empty or whitespace.</exception>
    Task<ImportSessionStartResult> StartFromStreamAsync(Stream? stream, string fileName, string? targetCookbookId, string userId, CancellationToken ct);
}
