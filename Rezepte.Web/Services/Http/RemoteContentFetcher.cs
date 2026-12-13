using System.IO.Compression;
using System.Net;
using Microsoft.Extensions.Options;
using Rezepte.Web.Configuration;
using Rezepte.Web.Security;

namespace Rezepte.Web.Services.Http;

/// <summary>
/// Reason why a remote download did not produce content.
/// </summary>
public enum RemoteContentFailure
{
    /// <summary>The download succeeded.</summary>
    None,

    /// <summary>The remote server answered with a non-success status code.</summary>
    HttpError,

    /// <summary>The request or a redirect targeted an address that is not allowed.</summary>
    AddressNotAllowed,

    /// <summary>The remote server returned more redirects than allowed.</summary>
    TooManyRedirects,

    /// <summary>The response exceeded the configured size limit.</summary>
    ResponseTooLarge,

    /// <summary>The remote server could not be reached or did not answer in time.</summary>
    RequestFailed
}

/// <summary>
/// Result of a remote download.
/// </summary>
/// <param name="Success">Whether content was downloaded.</param>
/// <param name="Content">Seekable content positioned at the start; <c>null</c> on failure.</param>
/// <param name="FileName">File name inferred from the URL or the response headers.</param>
/// <param name="StatusCode">Status code of the last response; <c>0</c> when no response was received.</param>
/// <param name="Failure">Reason of the failure; <see cref="RemoteContentFailure.None"/> on success.</param>
/// <param name="ContentType">Media type reported by the remote server, if any.</param>
public sealed record RemoteContentResult(
    bool Success,
    MemoryStream? Content,
    string FileName,
    HttpStatusCode StatusCode,
    RemoteContentFailure Failure = RemoteContentFailure.None,
    string? ContentType = null)
{
    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="failure">Reason of the failure.</param>
    /// <param name="statusCode">Status code of the last response, if any.</param>
    /// <returns>The failed result.</returns>
    public static RemoteContentResult Failed(RemoteContentFailure failure, HttpStatusCode statusCode = default) =>
        new(false, null, string.Empty, statusCode, failure);
}

/// <summary>
/// Downloads user controlled remote content.
/// </summary>
public interface IRemoteContentFetcher
{
    /// <summary>
    /// Downloads the resource behind <paramref name="uri"/> into a seekable memory stream using the
    /// configured response size limit, transparently decompressing encoded responses and inferring a file name.
    /// </summary>
    /// <param name="uri">URL that has already been validated with <see cref="Security.RemoteUrlGuard"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The download result.</returns>
    Task<RemoteContentResult> FetchAsync(Uri uri, CancellationToken ct);

    /// <summary>
    /// Downloads the resource behind <paramref name="uri"/> with an explicit response size limit.
    /// </summary>
    /// <param name="uri">URL that has already been validated with <see cref="Security.RemoteUrlGuard"/>.</param>
    /// <param name="maxResponseBytes">Maximum number of bytes accepted after decompression.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The download result.</returns>
    Task<RemoteContentResult> FetchAsync(Uri uri, long maxResponseBytes, CancellationToken ct);
}

/// <summary>
/// Downloads user controlled remote content through the <see cref="RemoteContentHttpClient"/> client.
/// Redirects are followed manually and every target is validated with <see cref="Security.RemoteUrlGuard"/>;
/// the response size is limited after decompression.
/// </summary>
/// <param name="httpClientFactory">Factory for the remote content client.</param>
/// <param name="options">Download limits.</param>
/// <param name="logger">Logger.</param>
public sealed class RemoteContentFetcher(
    IHttpClientFactory httpClientFactory,
    IOptions<RemoteContentOptions> options,
    ILogger<RemoteContentFetcher> logger) : IRemoteContentFetcher
{
    private const string DefaultFileName = "import-from-url";
    private const string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36 Edg/141.0.0.0";
    private const string BrowserAccept = "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7";
    private const string BrowserAcceptLanguage = "de,de-DE;q=0.9,en;q=0.8,en-GB;q=0.7,en-US;q=0.6";
    private const int CopyBufferSize = 81920;
    private static readonly Uri Referrer = new("https://www.bing.com/");

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly RemoteContentOptions _options = options.Value;
    private readonly ILogger<RemoteContentFetcher> _logger = logger;

    /// <inheritdoc />
    public Task<RemoteContentResult> FetchAsync(Uri uri, CancellationToken ct) =>
        FetchAsync(uri, _options.MaxResponseBytes, ct);

    /// <inheritdoc />
    public async Task<RemoteContentResult> FetchAsync(Uri uri, long maxResponseBytes, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxResponseBytes);

        // HttpClient.Timeout ends with the response headers, so the deadline covers redirects and the body as well.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(_options.RequestTimeout);
        try
        {
            return await FetchWithinDeadlineAsync(uri, maxResponseBytes, timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Remote request to {Uri} did not complete within {Timeout}", ForLog(uri), _options.RequestTimeout);
            return RemoteContentResult.Failed(RemoteContentFailure.RequestFailed);
        }
    }

    private async Task<RemoteContentResult> FetchWithinDeadlineAsync(Uri uri, long maxResponseBytes, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient(RemoteContentHttpClient.Name);
        client.Timeout = Timeout.InfiniteTimeSpan;

        var current = uri;
        for (var redirects = 0; ; redirects++)
        {
            HttpResponseMessage response;
            try
            {
                response = await SendAsync(client, current, ct).ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (FindBlockedAddress(ex) is { } blocked)
            {
                _logger.LogWarning("Remote request to {Uri} was blocked because host {Host} resolves to an internal address", ForLog(current), blocked.Host);
                return RemoteContentResult.Failed(RemoteContentFailure.AddressNotAllowed);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Remote request to {Uri} failed", ForLog(current));
                return RemoteContentResult.Failed(RemoteContentFailure.RequestFailed);
            }

            using (response)
            {
                if (IsRedirect(response.StatusCode))
                {
                    var next = await ResolveRedirectAsync(current, response, redirects, ct).ConfigureAwait(false);
                    if (next.Failure is { } failure)
                    {
                        return RemoteContentResult.Failed(failure, response.StatusCode);
                    }

                    current = next.Target!;
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    return RemoteContentResult.Failed(RemoteContentFailure.HttpError, response.StatusCode);
                }

                if (response.Content.Headers.ContentLength > maxResponseBytes)
                {
                    _logger.LogWarning("Remote response from {Uri} announced {Length} bytes, exceeding the limit of {Limit} bytes", ForLog(current), response.Content.Headers.ContentLength, maxResponseBytes);
                    return RemoteContentResult.Failed(RemoteContentFailure.ResponseTooLarge, response.StatusCode);
                }

                var content = new MemoryStream();
                try
                {
                    await using var remoteStream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                    await using var source = Decompress(remoteStream, response.Content.Headers.ContentEncoding);
                    if (!await CopyWithLimitAsync(source, content, maxResponseBytes, ct).ConfigureAwait(false))
                    {
                        _logger.LogWarning("Remote response from {Uri} exceeded the limit of {Limit} bytes", ForLog(current), maxResponseBytes);
                        await content.DisposeAsync().ConfigureAwait(false);
                        return RemoteContentResult.Failed(RemoteContentFailure.ResponseTooLarge, response.StatusCode);
                    }

                    content.Seek(0, SeekOrigin.Begin);
                }
                catch
                {
                    await content.DisposeAsync().ConfigureAwait(false);
                    throw;
                }

                return new RemoteContentResult(
                    true,
                    content,
                    InferFileName(uri, response),
                    response.StatusCode,
                    RemoteContentFailure.None,
                    response.Content.Headers.ContentType?.MediaType);
            }
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Uri uri, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);

        // Browser-like headers reduce the chance of a 403 from remote hosts.
        request.Headers.UserAgent.ParseAdd(BrowserUserAgent);
        request.Headers.Accept.ParseAdd(BrowserAccept);
        request.Headers.AcceptLanguage.ParseAdd(BrowserAcceptLanguage);
        request.Headers.Referrer = Referrer;

        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
    }

    private async Task<(Uri? Target, RemoteContentFailure? Failure)> ResolveRedirectAsync(
        Uri current,
        HttpResponseMessage response,
        int redirects,
        CancellationToken ct)
    {
        var location = response.Headers.Location;
        if (location is null)
        {
            return (null, RemoteContentFailure.HttpError);
        }

        if (redirects >= _options.MaxRedirects)
        {
            _logger.LogWarning("Remote request to {Uri} exceeded the limit of {Limit} redirects", ForLog(current), _options.MaxRedirects);
            return (null, RemoteContentFailure.TooManyRedirects);
        }

        var target = location.IsAbsoluteUri ? location : new Uri(current, location);
        if (current.Scheme == Uri.UriSchemeHttps && target.Scheme == Uri.UriSchemeHttp)
        {
            _logger.LogWarning("Redirect from {Uri} to {Target} was rejected because it downgrades HTTPS to HTTP", ForLog(current), ForLog(target));
            return (null, RemoteContentFailure.HttpError);
        }

        var (allowed, error, validated) = await RemoteUrlGuard.TryValidateAsync(target.AbsoluteUri, ct).ConfigureAwait(false);
        if (!allowed || validated is null)
        {
            _logger.LogWarning("Redirect from {Uri} to {Target} was rejected: {Reason}", ForLog(current), ForLog(target), error);
            return (null, RemoteContentFailure.AddressNotAllowed);
        }

        return (validated, null);
    }

    // Query strings and fragments may carry signatures or tokens, so they are not logged.
    private static string ForLog(Uri uri) => uri.GetLeftPart(UriPartial.Path);

    private static bool IsRedirect(HttpStatusCode statusCode) => statusCode is
        HttpStatusCode.MultipleChoices or
        HttpStatusCode.MovedPermanently or
        HttpStatusCode.Found or
        HttpStatusCode.SeeOther or
        HttpStatusCode.TemporaryRedirect or
        HttpStatusCode.PermanentRedirect;

    private static BlockedRemoteAddressException? FindBlockedAddress(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is BlockedRemoteAddressException blocked)
            {
                return blocked;
            }
        }

        return null;
    }

    private static async Task<bool> CopyWithLimitAsync(Stream source, Stream destination, long maxBytes, CancellationToken ct)
    {
        var buffer = new byte[CopyBufferSize];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                return false;
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
        }

        return true;
    }

    private static Stream Decompress(Stream remoteStream, IEnumerable<string> contentEncodings)
    {
        var encodings = contentEncodings
            .Select(e => e?.Trim().ToLowerInvariant())
            .Where(e => !string.IsNullOrEmpty(e))
            .ToArray();

        // Encodings are applied in the listed order, so decompression must reverse that order.
        var source = remoteStream;
        for (var i = encodings.Length - 1; i >= 0; i--)
        {
            switch (encodings[i])
            {
                case "br":
                case "brotli":
                    source = new BrotliStream(source, CompressionMode.Decompress, leaveOpen: true);
                    break;
                case "gzip":
                    source = new GZipStream(source, CompressionMode.Decompress, leaveOpen: true);
                    break;
                case "deflate":
                    source = new DeflateStream(source, CompressionMode.Decompress, leaveOpen: true);
                    break;
                default:
                    // Unknown encoding: fall back to the raw stream.
                    return remoteStream;
            }
        }

        return source;
    }

    private static string InferFileName(Uri uri, HttpResponseMessage response)
    {
        var fileName = Path.GetFileName(uri.LocalPath);
        if (!string.IsNullOrWhiteSpace(fileName)) return fileName;

        var contentDisposition = response.Content.Headers.ContentDisposition;
        if (!string.IsNullOrWhiteSpace(contentDisposition?.FileNameStar))
            return contentDisposition.FileNameStar.Trim('"');
        if (!string.IsNullOrWhiteSpace(contentDisposition?.FileName))
            return contentDisposition.FileName.Trim('"');

        return DefaultFileName;
    }
}
