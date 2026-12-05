using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Rezepte.Web.Entities;
using Rezepte.Web.Services;
using Rezepte.Web.Services.Import;
using Rezepte.Web.Services.Import.Plugins;
using Xunit;

namespace Rezepte.Tests.Services.Import;

/// <summary>
/// Unit tests for <see cref="ImportSessionService"/>, the in-process import session start
/// introduced for issue #254.
/// </summary>
public sealed class ImportSessionServiceTests
{
    private const string UserId = "user-1";

    /// <summary>
    /// Verifies that an empty stream is rejected with <see cref="ImportSessionStartError.NoFile"/>
    /// before any cookbook lookup or orchestrator work happens.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldReturnNoFile_WhenStreamEmpty()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Strict);
        var service = CreateService(cookbookService, pluginManager);

        var result = await service.StartFromStreamAsync(new MemoryStream(), "photo.png", null, UserId, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be(ImportSessionStartError.NoFile);
        result.SessionId.Should().BeNull();
        cookbookService.VerifyNoOtherCalls();
    }

    /// <summary>
    /// Verifies that a null stream is rejected with <see cref="ImportSessionStartError.NoFile"/>.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldReturnNoFile_WhenStreamNull()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Strict);
        var service = CreateService(cookbookService, pluginManager);

        var result = await service.StartFromStreamAsync(null, "photo.png", null, UserId, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be(ImportSessionStartError.NoFile);
    }

    /// <summary>
    /// Verifies that a target cookbook that does not exist or does not belong to the user is
    /// rejected with <see cref="ImportSessionStartError.CookbookNotFound"/> and the import is
    /// never started.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldReturnCookbookNotFound_WhenCookbookMissing()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        cookbookService
            .Setup(service => service.GetByIdAsync(UserId, "missing-cookbook", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cookbook?)null);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Strict);
        var service = CreateService(cookbookService, pluginManager);

        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
        var result = await service.StartFromStreamAsync(stream, "photo.png", "missing-cookbook", UserId, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be(ImportSessionStartError.CookbookNotFound);
        result.SessionId.Should().BeNull();
    }

    /// <summary>
    /// Verifies that the cookbook ownership validation runs before any byte is read from a
    /// non-seekable upload stream: a missing target cookbook must not pay the memory and
    /// I/O cost of buffering an upload that is guaranteed to be rejected.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldNotReadStream_WhenCookbookMissing()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        cookbookService
            .Setup(service => service.GetByIdAsync(UserId, "missing-cookbook", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cookbook?)null);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Strict);
        var service = CreateService(cookbookService, pluginManager);

        await using var stream = new TrackingNonSeekableReadStream([1, 2, 3]);
        var result = await service.StartFromStreamAsync(stream, "photo.png", "missing-cookbook", UserId, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be(ImportSessionStartError.CookbookNotFound);
        stream.BytesRead.Should().Be(0);
    }

    /// <summary>
    /// Verifies that a valid stream starts an import session through the orchestrator and
    /// returns its session id.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldReturnSessionId_WhenStartSucceeds()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        // Loose behavior: the orchestrator's handler acquisition happens in the background
        // task after the session id has already been returned; the success-path assertion only
        // covers the synchronous start.
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Loose);
        var service = CreateService(cookbookService, pluginManager);

        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
        var result = await service.StartFromStreamAsync(stream, "photo.png", null, UserId, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.Error.Should().BeNull();
        result.SessionId.Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// Verifies that technical failures while copying or starting the session are mapped to
    /// <see cref="ImportSessionStartError.Failure"/> instead of propagating as exceptions.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldReturnFailure_WhenStreamThrows()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Strict);
        var service = CreateService(cookbookService, pluginManager);

        await using var stream = new ThrowingReadStream();
        var result = await service.StartFromStreamAsync(stream, "photo.png", null, UserId, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be(ImportSessionStartError.Failure);
        result.ErrorMessage.Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// Verifies that an empty non-seekable stream is rejected with
    /// <see cref="ImportSessionStartError.NoFile"/> instead of silently starting a session.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldReturnNoFile_WhenNonSeekableStreamEmpty()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Strict);
        var service = CreateService(cookbookService, pluginManager);

        await using var stream = new NonSeekableReadStream([]);
        var result = await service.StartFromStreamAsync(stream, "photo.png", null, UserId, CancellationToken.None);

        result.Success.Should().BeFalse();
        result.Error.Should().Be(ImportSessionStartError.NoFile);
        result.SessionId.Should().BeNull();
        cookbookService.VerifyNoOtherCalls();
    }

    /// <summary>
    /// Verifies that a non-seekable stream with content is buffered once and starts an
    /// import session like a seekable stream.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task StartFromStreamAsync_ShouldReturnSessionId_WhenNonSeekableStreamHasContent()
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Loose);
        var service = CreateService(cookbookService, pluginManager);

        await using var stream = new NonSeekableReadStream([1, 2, 3]);
        var result = await service.StartFromStreamAsync(stream, "photo.png", null, UserId, CancellationToken.None);

        result.Success.Should().BeTrue();
        result.SessionId.Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// Verifies that a missing user id is rejected as a contract violation before any
    /// cookbook lookup or session start happens.
    /// </summary>
    /// <param name="userId">The invalid user id.</param>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task StartFromStreamAsync_ShouldThrowArgumentException_WhenUserIdMissing(string? userId)
    {
        var cookbookService = new Mock<ICookbookService>(MockBehavior.Strict);
        var pluginManager = new Mock<IPluginManager>(MockBehavior.Strict);
        var service = CreateService(cookbookService, pluginManager);

        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
        var act = () => service.StartFromStreamAsync(stream, "photo.png", null, userId!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>();
        cookbookService.VerifyNoOtherCalls();
    }

    private static ImportSessionService CreateService(Mock<ICookbookService> cookbookService, Mock<IPluginManager> pluginManager)
    {
        var orchestrator = new ImportOrchestrator(
            Mock.Of<IServiceScopeFactory>(),
            pluginManager.Object,
            NullLogger<ImportOrchestrator>.Instance);
        return new ImportSessionService(cookbookService.Object, orchestrator, NullLogger<ImportSessionService>.Instance);
    }

    private sealed class NonSeekableReadStream : MemoryStream
    {
        public NonSeekableReadStream(byte[] content)
            : base(content)
        {
        }

        public override bool CanSeek => false;
    }

    private sealed class TrackingNonSeekableReadStream : MemoryStream
    {
        public TrackingNonSeekableReadStream(byte[] content)
            : base(content)
        {
        }

        public int BytesRead { get; private set; }

        public override bool CanSeek => false;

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

    private sealed class ThrowingReadStream : MemoryStream
    {
        public ThrowingReadStream()
            : base(new byte[] { 1, 2, 3 })
        {
        }

        public override async Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
        {
            var partialBytes = new byte[] { 1 };
            await destination.WriteAsync(partialBytes, 0, partialBytes.Length, cancellationToken);
            throw new IOException("Simulated read failure.");
        }
    }
}
