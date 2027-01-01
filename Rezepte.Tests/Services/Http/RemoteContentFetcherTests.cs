using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Rezepte.Web.Configuration;
using Rezepte.Web.Security;
using Rezepte.Web.Services.Http;
using Xunit;

namespace Rezepte.Tests.Services.Http;

/// <summary>
/// Class representing the remote content fetcher tests.
/// </summary>
public class RemoteContentFetcherTests
{
    /// <summary>
    /// Fetch async should return seekable content and file name from url.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldReturnSeekableContentAndFileNameFromUrl()
    {
        var fetcher = CreateFetcher(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes("<html></html>"))
        });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/recipes/dish.html"), CancellationToken.None);

        result.Success.Should().BeTrue();
        result.FileName.Should().Be("dish.html");
        result.Content!.Position.Should().Be(0);
        new StreamReader(result.Content).ReadToEnd().Should().Be("<html></html>");
    }

    /// <summary>
    /// Fetch async should decompress gzipped content.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldDecompressGzippedContent()
    {
        var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionMode.Compress, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes("compressed payload"));
        }

        var content = new ByteArrayContent(compressed.ToArray());
        content.Headers.ContentEncoding.Add("gzip");
        var fetcher = CreateFetcher(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/page.html"), CancellationToken.None);

        new StreamReader(result.Content!).ReadToEnd().Should().Be("compressed payload");
    }

    /// <summary>
    /// Fetch async should fall back to content disposition file name.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldFallBackToContentDispositionFileName()
    {
        var content = new ByteArrayContent(Encoding.UTF8.GetBytes("payload"));
        content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = "\"export.zip\"" };
        var fetcher = CreateFetcher(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/"), CancellationToken.None);

        result.FileName.Should().Be("export.zip");
    }

    /// <summary>
    /// A non-success status is reported without reading or exposing the remote response body.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldReportHttpError_WithoutContent()
    {
        var fetcher = CreateFetcher(new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("blocked")
        });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/page.html"), CancellationToken.None);

        result.Success.Should().BeFalse();
        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        result.Failure.Should().Be(RemoteContentFailure.HttpError);
        result.Content.Should().BeNull();
    }

    /// <summary>
    /// The fetcher uses the dedicated remote content client.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldUseRemoteContentClient()
    {
        var factory = CreateFactory(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") }, out _);
        var fetcher = new RemoteContentFetcher(factory.Object, Options.Create(new RemoteContentOptions()), NullLogger<RemoteContentFetcher>.Instance);

        await fetcher.FetchAsync(new Uri("https://example.com/page.html"), CancellationToken.None);

        factory.Verify(f => f.CreateClient(RemoteContentHttpClient.Name), Times.Once);
    }

    /// <summary>
    /// Redirects to internal addresses are rejected before they are requested.
    /// </summary>
    /// <param name="location">Redirect target.</param>
    [Theory]
    [InlineData("http://127.0.0.1/admin")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("http://10.0.0.5/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://localhost/")]
    [InlineData("file:///etc/passwd")]
    public async Task FetchAsync_ShouldRejectRedirectToInternalAddress(string location)
    {
        var requests = new List<Uri>();
        var fetcher = CreateFetcher(request =>
        {
            requests.Add(request.RequestUri!);
            return Redirect(HttpStatusCode.Found, location);
        });

        var result = await fetcher.FetchAsync(new Uri("http://93.184.216.34/recipe"), CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Failure.Should().Be(RemoteContentFailure.AddressNotAllowed);
        result.Content.Should().BeNull();
        requests.Should().ContainSingle();
    }

    /// <summary>
    /// Relative redirects to public addresses are followed and validated.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldFollowRedirectToPublicAddress()
    {
        var requests = new List<Uri>();
        var fetcher = CreateFetcher(request =>
        {
            requests.Add(request.RequestUri!);
            return request.RequestUri!.AbsolutePath == "/start"
                ? Redirect(HttpStatusCode.MovedPermanently, "/target.html")
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("final") };
        });

        var result = await fetcher.FetchAsync(new Uri("https://93.184.216.34/start"), CancellationToken.None);

        result.Success.Should().BeTrue();
        new StreamReader(result.Content!).ReadToEnd().Should().Be("final");
        requests.Should().Equal(new Uri("https://93.184.216.34/start"), new Uri("https://93.184.216.34/target.html"));
    }

    /// <summary>
    /// The number of followed redirects is limited.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldStopAfterMaxRedirects()
    {
        var requests = 0;
        var fetcher = CreateFetcher(
            _ =>
            {
                requests++;
                return Redirect(HttpStatusCode.TemporaryRedirect, "https://93.184.216.34/loop");
            },
            new RemoteContentOptions { MaxRedirects = 2 });

        var result = await fetcher.FetchAsync(new Uri("https://93.184.216.34/loop"), CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.TooManyRedirects);
        requests.Should().Be(3);
    }

    /// <summary>
    /// Responses announcing a length above the limit are rejected without reading them.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldRejectAnnouncedContentLengthAboveLimit()
    {
        var fetcher = CreateFetcher(
            _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[11]) },
            new RemoteContentOptions { MaxResponseBytes = 10 });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/big.zip"), CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.ResponseTooLarge);
        result.Content.Should().BeNull();
    }

    /// <summary>
    /// The limit applies to the decompressed size, so small compressed payloads cannot exhaust memory.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldRejectDecompressedContentAboveLimit()
    {
        var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionMode.Compress, leaveOpen: true))
        {
            gzip.Write(new byte[100_000]);
        }

        var fetcher = CreateFetcher(
            _ =>
            {
                var content = new ByteArrayContent(compressed.ToArray());
                content.Headers.ContentEncoding.Add("gzip");
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
            },
            new RemoteContentOptions { MaxResponseBytes = 1_000 });

        compressed.Length.Should().BeLessThan(1_000);
        var result = await fetcher.FetchAsync(new Uri("https://example.com/bomb"), CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.ResponseTooLarge);
    }

    /// <summary>
    /// An explicit size limit overrides the configured default.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldApplyExplicitLimit()
    {
        var fetcher = CreateFetcher(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[20]) });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/image.png"), 10, CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.ResponseTooLarge);
    }

    /// <summary>
    /// Connections blocked by the remote content handler are reported as not allowed.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldReportBlockedConnection()
    {
        var fetcher = CreateFetcher(_ => throw new HttpRequestException("connect failed", new BlockedRemoteAddressException("rebind.example")));

        var result = await fetcher.FetchAsync(new Uri("https://rebind.example/"), CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.AddressNotAllowed);
    }

    /// <summary>
    /// Other connection errors are reported as request failures.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldReportRequestFailure()
    {
        var fetcher = CreateFetcher(_ => throw new HttpRequestException("connection refused"));

        var result = await fetcher.FetchAsync(new Uri("https://example.com/"), CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.RequestFailed);
    }

    /// <summary>
    /// The media type of the response is reported.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldReportContentType()
    {
        var content = new ByteArrayContent([1, 2, 3]);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        var fetcher = CreateFetcher(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/image.png"), CancellationToken.None);

        result.ContentType.Should().Be("image/png");
    }

    /// <summary>
    /// Redirects from HTTPS to HTTP are not followed.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldRejectHttpsToHttpDowngrade()
    {
        var requests = 0;
        var fetcher = CreateFetcher(_ =>
        {
            requests++;
            return Redirect(HttpStatusCode.Found, "http://93.184.216.34/plain");
        });

        var result = await fetcher.FetchAsync(new Uri("https://93.184.216.34/secure"), CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.HttpError);
        result.StatusCode.Should().Be(HttpStatusCode.Found);
        requests.Should().Be(1);
    }

    /// <summary>
    /// HTTP 300 responses with a location are followed like other redirects.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldFollowMultipleChoicesRedirect()
    {
        var fetcher = CreateFetcher(request => request.RequestUri!.AbsolutePath == "/start"
            ? Redirect(HttpStatusCode.MultipleChoices, "/target")
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("final") });

        var result = await fetcher.FetchAsync(new Uri("https://93.184.216.34/start"), CancellationToken.None);

        result.Success.Should().BeTrue();
    }

    /// <summary>
    /// A response body that stalls after the headers is aborted by the request timeout.
    /// </summary>
    [Fact]
    public async Task FetchAsync_ShouldTimeOutStalledBody()
    {
        var fetcher = CreateFetcher(
            _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new StallingStream()) },
            new RemoteContentOptions { RequestTimeout = TimeSpan.FromMilliseconds(200) });

        var result = await fetcher.FetchAsync(new Uri("https://example.com/image.png"), CancellationToken.None);

        result.Failure.Should().Be(RemoteContentFailure.RequestFailed);
    }

    // stub-check: intentional - fake Stream that only supports the hanging read this test
    // needs; every other member is permanently unsupported, matching real Stream subclasses.
    private sealed class StallingStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException(); // stub-check: intentional
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); } // stub-check: intentional
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException(); // stub-check: intentional
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException(); // stub-check: intentional
        public override void SetLength(long value) => throw new NotSupportedException(); // stub-check: intentional
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException(); // stub-check: intentional
    }

    private static HttpResponseMessage Redirect(HttpStatusCode statusCode, string location)
    {
        var response = new HttpResponseMessage(statusCode);
        response.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
        return response;
    }

    private static RemoteContentFetcher CreateFetcher(HttpResponseMessage response) =>
        CreateFetcher(_ => response);

    private static RemoteContentFetcher CreateFetcher(Func<HttpRequestMessage, HttpResponseMessage> responder, RemoteContentOptions? options = null)
    {
        var factory = CreateFactory(responder, out _);
        return new RemoteContentFetcher(factory.Object, Options.Create(options ?? new RemoteContentOptions()), NullLogger<RemoteContentFetcher>.Instance);
    }

    private static Mock<IHttpClientFactory> CreateFactory(Func<HttpRequestMessage, HttpResponseMessage> responder, out Mock<HttpMessageHandler> handler)
    {
        handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns((HttpRequestMessage request, CancellationToken _) => Task.FromResult(responder(request)));

        var factory = new Mock<IHttpClientFactory>();
        var messageHandler = handler.Object;
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(() => new HttpClient(messageHandler, disposeHandler: false));
        return factory;
    }
}
