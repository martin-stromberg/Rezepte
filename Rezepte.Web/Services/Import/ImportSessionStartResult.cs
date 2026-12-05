namespace Rezepte.Web.Services.Import;

/// <summary>
/// Result of starting an import session from a stream. Callers map the outcome to
/// HTTP status codes (API endpoints) or user-facing messages (interactive dialog).
/// </summary>
public sealed record ImportSessionStartResult
{
    /// <summary>Whether the import session was started successfully.</summary>
    public bool Success { get; init; }

    /// <summary>Identifier of the created import session, when successful.</summary>
    public string? SessionId { get; init; }

    /// <summary>The failure kind, when the start did not succeed.</summary>
    public ImportSessionStartError? Error { get; init; }

    /// <summary>Technical detail message for failures.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Creates a successful result for the given session id.
    /// </summary>
    /// <param name="sessionId">The session id parameter.</param>
    /// <returns>The result.</returns>
    public static ImportSessionStartResult Ok(string sessionId)
        => new() { Success = true, SessionId = sessionId };

    /// <summary>
    /// Creates a result indicating that no usable file content was provided.
    /// </summary>
    /// <returns>The result.</returns>
    public static ImportSessionStartResult NoFile()
        => new() { Error = ImportSessionStartError.NoFile };

    /// <summary>
    /// Creates a result indicating that the interactive user identifier is missing.
    /// </summary>
    /// <returns>The result.</returns>
    internal static ImportSessionStartResult UserMissing()
        => new() { Error = ImportSessionStartError.UserMissing };

    /// <summary>
    /// Creates a result indicating that the target cookbook was not found or is not owned.
    /// </summary>
    /// <returns>The result.</returns>
    public static ImportSessionStartResult CookbookNotFound()
        => new() { Error = ImportSessionStartError.CookbookNotFound };

    /// <summary>
    /// Creates a result indicating a technical failure while starting the session.
    /// </summary>
    /// <param name="message">The message parameter.</param>
    /// <returns>The result.</returns>
    public static ImportSessionStartResult Failed(string message)
        => new() { Error = ImportSessionStartError.Failure, ErrorMessage = message };
}
