namespace Rezepte.Web.Configuration;

/// <summary>
/// Limits applied when the server downloads user controlled remote content (URL import).
/// </summary>
public sealed class RemoteContentOptions
{
    /// <summary>
    /// Maximum number of bytes accepted for a remote response after decompression.
    /// </summary>
    public long MaxResponseBytes { get; set; } = 52_428_800;

    /// <summary>
    /// Maximum number of HTTP redirects that are followed. Every redirect target is validated again.
    /// </summary>
    public int MaxRedirects { get; set; } = 5;

    /// <summary>
    /// Maximum time for the whole download, including redirects and reading the response body.
    /// </summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
