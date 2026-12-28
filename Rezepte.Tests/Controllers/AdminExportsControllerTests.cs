using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Moq;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Controllers;
using Rezepte.Web.Services;
using Rezepte.Web.Services.BackgroundJobs;
using Rezepte.Web.Services.Export;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// Unit and integration tests verifying that <see cref="AdminExportsController"/> returns
/// generic client error messages while logging exception details server-side (Security F-06).
/// </summary>
public sealed class AdminExportsControllerTests
{
    private const string SensitiveValidationMessage = "ZIP header offset 0x0042 corrupt at /srv/rezepte/tmp/restore-secret.zip";
    private const string SensitiveDatabaseMessage = "SQLite Error 1: no such table 'Users' in /var/lib/rezepte/prod.db";
    private const string SensitiveQueueMessage = "Job queue backing store unavailable at /var/lib/rezepte/jobs.db";

    /// <summary>
    /// Restore returns HTTP 400 with a generic ProblemDetails message and logs the original
    /// InvalidDataException server-side without exposing ex.Message to the client.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldReturnGenericBadRequestAndLogDetails_WhenInvalidDataExceptionThrown()
    {
        var exportService = new Mock<IExportService>();
        var jobQueue = new Mock<IBackgroundJobQueue>();
        var logger = new CapturingLogger<AdminExportsController>();
        var expectedException = new InvalidDataException(SensitiveValidationMessage);

        exportService
            .Setup(s => s.RestoreFromZipAsync(It.IsAny<Stream>(), "admin-1", It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        var sut = CreateSut(exportService.Object, jobQueue.Object, logger);
        var file = CreateFormFile("backup.zip", "not-a-valid-zip"u8.ToArray());

        var result = await sut.Restore(file);

        var problem = result.Should().BeOfType<BadRequestObjectResult>().Subject.Value
            .Should().BeOfType<ProblemDetails>().Subject;
        problem.Title.Should().Be("Invalid restore archive");
        problem.Detail.Should().Be("The uploaded restore archive is invalid or could not be processed.");
        problem.Detail.Should().NotContain(SensitiveValidationMessage);
        problem.Detail.Should().NotContain("/srv/rezepte");

        logger.Entries.Should().ContainSingle(entry =>
            entry.Level == LogLevel.Warning
            && ReferenceEquals(entry.Exception, expectedException)
            && entry.Exception.Message == SensitiveValidationMessage);
    }

    /// <summary>
    /// Restore returns HTTP 500 with a generic ProblemDetails message and logs the original
    /// exception server-side without exposing ex.Message to the client.
    /// </summary>
    [Fact]
    public async Task Restore_ShouldReturnGenericServerErrorAndLogDetails_WhenUnexpectedExceptionThrown()
    {
        var exportService = new Mock<IExportService>();
        var jobQueue = new Mock<IBackgroundJobQueue>();
        var logger = new CapturingLogger<AdminExportsController>();
        var expectedException = new InvalidOperationException(SensitiveDatabaseMessage);

        exportService
            .Setup(s => s.RestoreFromZipAsync(It.IsAny<Stream>(), "admin-1", It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        var sut = CreateSut(exportService.Object, jobQueue.Object, logger);
        var file = CreateFormFile("backup.zip", "payload"u8.ToArray());

        var result = await sut.Restore(file);

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var problem = objectResult.Value.Should().BeOfType<ProblemDetails>().Subject;
        problem.Title.Should().Be("Restore failed");
        problem.Detail.Should().Be("An internal error occurred while restoring the backup.");
        problem.Detail.Should().NotContain(SensitiveDatabaseMessage);
        problem.Detail.Should().NotContain("SQLite");
        problem.Detail.Should().NotContain("/var/lib/rezepte");

        logger.Entries.Should().ContainSingle(entry =>
            entry.Level == LogLevel.Error
            && ReferenceEquals(entry.Exception, expectedException)
            && entry.Exception.Message == SensitiveDatabaseMessage);
    }

    /// <summary>
    /// ExportAll returns HTTP 500 with a generic ProblemDetails message and logs the original
    /// exception server-side without exposing ex.Message to the client.
    /// </summary>
    [Fact]
    public async Task ExportAll_ShouldReturnGenericServerErrorAndLogDetails_WhenQueueFails()
    {
        var exportService = new Mock<IExportService>();
        var jobQueue = new Mock<IBackgroundJobQueue>();
        var logger = new CapturingLogger<AdminExportsController>();
        var expectedException = new InvalidOperationException(SensitiveQueueMessage);

        jobQueue
            .Setup(q => q.EnqueueAsync("export:all", It.IsAny<string>(), "admin-1", It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        var sut = CreateSut(exportService.Object, jobQueue.Object, logger);

        var result = await sut.ExportAll();

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var problem = objectResult.Value.Should().BeOfType<ProblemDetails>().Subject;
        problem.Title.Should().Be("Admin export failed");
        problem.Detail.Should().Be("An internal error occurred while queuing the admin export.");
        problem.Detail.Should().NotContain(SensitiveQueueMessage);
        problem.Detail.Should().NotContain("/var/lib/rezepte");

        logger.Entries.Should().ContainSingle(entry =>
            entry.Level == LogLevel.Error
            && ReferenceEquals(entry.Exception, expectedException)
            && entry.Exception.Message == SensitiveQueueMessage);
    }

    /// <summary>
    /// Uploading a corrupted archive over HTTP returns HTTP 400 with a generic ProblemDetails body
    /// and does not leak ZipArchive parser messages or temp paths.
    /// </summary>
    [Fact]
    public async Task RestoreEndpoint_ShouldNotExposeInternalParserDetails_ForCorruptedArchive()
    {
        await using var factory = new SqliteFileWebApplicationFactory(
            Path.Combine(Path.GetTempPath(), $"rezepte-restore-err-corrupt-{Guid.NewGuid():N}.db"));
        using var client = CreateAdminClient(factory);

        using var content = CreateMultipartZipContent("corrupt.zip", "definitely-not-a-zip-archive"u8.ToArray());
        using var response = await client.PostAsync("/api/admin/exports/restore", content);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().NotContain("End of Central Directory");
        body.Should().NotContain("ZipArchive");
        body.Should().NotContain("rezepte-restore-");

        using var document = JsonDocument.Parse(body);
        document.RootElement.GetProperty("title").GetString().Should().Be("Invalid restore archive");
        document.RootElement.GetProperty("detail").GetString()
            .Should().Be("The uploaded restore archive is invalid or could not be processed.");
    }

    /// <summary>
    /// HTTP 400 and HTTP 500 restore error responses do not contain internal exception messages
    /// thrown by <see cref="IExportService"/>.
    /// </summary>
    /// <param name="throwInvalidData">Whether the fake export service throws <see cref="InvalidDataException"/> (true) or <see cref="InvalidOperationException"/> (false).</param>
    /// <param name="expectedStatus">The HTTP status code the endpoint is expected to return for that exception.</param>
    /// <param name="expectedTitle">The problem-details title the endpoint is expected to return for that exception.</param>
    [Theory]
    [InlineData(true, HttpStatusCode.BadRequest, "Invalid restore archive")]
    [InlineData(false, HttpStatusCode.InternalServerError, "Restore failed")]
    public async Task RestoreEndpoint_ShouldNotLeakExceptionMessageInApiResponse(
        bool throwInvalidData,
        HttpStatusCode expectedStatus,
        string expectedTitle)
    {
        var sentinelMessage = throwInvalidData ? SensitiveValidationMessage : SensitiveDatabaseMessage;
        Exception exceptionToThrow = throwInvalidData
            ? new InvalidDataException(sentinelMessage)
            : new InvalidOperationException(sentinelMessage);

        await using var factory = new FailingRestoreWebApplicationFactory(
            Path.Combine(Path.GetTempPath(), $"rezepte-restore-err-api-{Guid.NewGuid():N}.db"),
            exceptionToThrow);
        using var client = CreateAdminClient(factory);

        using var content = CreateMultipartZipContent("backup.zip", Encoding.UTF8.GetBytes("placeholder"));
        using var response = await client.PostAsync("/api/admin/exports/restore", content);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(expectedStatus);
        body.Should().NotContain(sentinelMessage);
        body.Should().NotContain("/srv/rezepte");
        body.Should().NotContain("/var/lib/rezepte");
        body.Should().NotContain("SQLite");

        using var document = JsonDocument.Parse(body);
        document.RootElement.GetProperty("title").GetString().Should().Be(expectedTitle);
        document.RootElement.GetProperty("detail").GetString().Should().NotBeNullOrWhiteSpace();
    }

    private static AdminExportsController CreateSut(
        IExportService exportService,
        IBackgroundJobQueue jobQueue,
        ILogger<AdminExportsController> logger)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "admin-1"),
            new Claim(ClaimTypes.Role, "Admin")
        ], "Test"));

        return new AdminExportsController(exportService, jobQueue, logger)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            }
        };
    }

    private static IFormFile CreateFormFile(string fileName, byte[] content)
    {
        var stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, "file", fileName);
    }

    private static HttpClient CreateAdminClient(SqliteFileWebApplicationFactory factory)
    {
        var tokenService = factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateToken($"admin-{Guid.NewGuid():N}", "admin-user", isAdmin: true);
        var client = factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static MultipartFormDataContent CreateMultipartZipContent(string fileName, byte[] payload)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        content.Add(fileContent, "file", fileName);
        return content;
    }

    private sealed record CapturedLogEntry(LogLevel Level, string Message, Exception? Exception);

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<CapturedLogEntry> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new CapturedLogEntry(logLevel, formatter(state, exception), exception));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }

    private sealed class FailingRestoreWebApplicationFactory : SqliteFileWebApplicationFactory
    {
        private readonly Exception _exceptionToThrow;

        public FailingRestoreWebApplicationFactory(string databasePath, Exception exceptionToThrow)
            : base(databasePath)
        {
            _exceptionToThrow = exceptionToThrow;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IExportService>();
                services.AddScoped<IExportService>(_ => new FailingRestoreExportService(_exceptionToThrow));
            });
        }
    }

    // This fake only exercises RestoreFromZipAsync; the other two members must never be
    // called by this test and throw permanently on purpose (not forgotten placeholders).
    private sealed class FailingRestoreExportService(Exception exceptionToThrow) : IExportService
    {
        public Task<Stream> ExportUserAsync(string userId, bool includeImages, bool includePdf, CancellationToken ct = default)
            => throw new NotSupportedException(); // stub-check: intentional

        public Task<Stream> ExportAllAsync(string adminUserId, bool includeImages, bool includePdf, CancellationToken ct = default)
            => throw new NotSupportedException(); // stub-check: intentional

        public Task RestoreFromZipAsync(Stream zipStream, string adminUserId, CancellationToken ct = default)
            => throw exceptionToThrow;
    }
}
