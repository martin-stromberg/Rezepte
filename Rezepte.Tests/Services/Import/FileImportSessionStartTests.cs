using FluentAssertions;
using Microsoft.AspNetCore.Components.Forms;
using Moq;
using Rezepte.Web.Services.Import;
using Xunit;

namespace Rezepte.Tests.Services.Import;

/// <summary>
/// Tests the interactive file import start decision independently from the dialog rendering.
/// </summary>
public sealed class FileImportSessionStartTests
{
    /// <summary>
    /// Verifies that a missing user identifier prevents the browser upload stream from being opened.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartAsync_ShouldNotOpenUploadStream_WhenUserIdMissing()
    {
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var file = new TrackingBrowserFile([1, 2, 3]);

        var result = await FileImportSessionStart.StartAsync(file, null, null, importSessions.Object);

        result.Error.Should().Be(ImportSessionStartError.UserMissing);
        file.OpenReadStreamCallCount.Should().Be(0);
        file.BytesRead.Should().Be(0);
        importSessions.VerifyNoOtherCalls();
    }

    /// <summary>
    /// Verifies that the original browser file stream is passed to the import session service
    /// without an additional memory-copy layer.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartAsync_ShouldPassOriginalStream_WhenUserExists()
    {
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var file = new TrackingBrowserFile([1, 2, 3]);
        importSessions
            .Setup(service => service.StartFromStreamAsync(
                It.Is<Stream>(stream => ReferenceEquals(stream, file.Stream)),
                file.Name,
                null,
                "user-1",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImportSessionStartResult.Ok("session-1"));

        var result = await FileImportSessionStart.StartAsync(file, null, "user-1", importSessions.Object);

        result.SessionId.Should().Be("session-1");
        file.OpenReadStreamCallCount.Should().Be(1);
        importSessions.VerifyAll();
    }

    private sealed class TrackingBrowserFile : IBrowserFile
    {
        public TrackingBrowserFile(byte[] content)
        {
            Stream = new TrackingReadStream(content);
        }

        public TrackingReadStream Stream { get; }
        public int OpenReadStreamCallCount { get; private set; }
        public int BytesRead => Stream.BytesRead;
        public string ContentType => "application/octet-stream";
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public string Name => "photo.png";
        public long Size => Stream.Length;

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default)
        {
            OpenReadStreamCallCount++;
            return Stream;
        }
    }

    private sealed class TrackingReadStream : MemoryStream
    {
        public TrackingReadStream(byte[] content)
            : base(content)
        {
        }

        public int BytesRead { get; private set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = base.Read(buffer, offset, count);
            BytesRead += read;
            return read;
        }

        public override int Read(Span<byte> buffer)
        {
            var read = base.Read(buffer);
            BytesRead += read;
            return read;
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            var read = await base.ReadAsync(buffer, offset, count, cancellationToken);
            BytesRead += read;
            return read;
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await base.ReadAsync(buffer, cancellationToken);
            BytesRead += read;
            return read;
        }
    }
}
