using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Extensions;
using Rezepte.Web.Middleware;
using Xunit;

namespace Rezepte.Tests.Extensions;

/// <summary>
/// Tests for logging retention limits, central sensitive-data redaction, request-log sanitization,
/// and security/operations logging documentation (Security F-09).
/// </summary>
public sealed class LoggingSecurityTests
{
    /// <summary>
    /// Default retention constants enforce traceable size, count, and age limits.
    /// </summary>
    [Fact]
    public void Defaults_ShouldDefineBoundedSizeCountAndAgeRetention()
    {
        LoggingExtensions.DefaultFileSizeLimitBytes.Should().Be(10L * 1024 * 1024);
        LoggingExtensions.DefaultRetainedFileCountLimit.Should().Be(14);
        LoggingExtensions.DefaultRetainedFileTimeLimit.Should().Be(TimeSpan.FromDays(7));
    }

    /// <summary>
    /// Production logger configuration rolls files on size limit and enforces retainedFileCountLimit.
    /// </summary>
    [Fact]
    public void CreateLoggerConfiguration_ShouldRollOnSizeLimitAndEnforceFileCountRetention()
    {
        var logDir = CreateTempLogDirectory();
        try
        {
            const int maxFiles = 3;
            const long smallFileLimit = 512;

            using (var logger = LoggingExtensions.CreateLoggerConfiguration(
                logDir,
                buffered: false,
                fileSizeLimitBytes: smallFileLimit,
                retainedFileCountLimit: maxFiles,
                retainedFileTimeLimit: TimeSpan.FromDays(7)).CreateLogger())
            {
                var payload = new string('A', 200);
                for (var i = 0; i < 20; i++)
                {
                    logger.Information("Retention flood event {Index}: {Payload}", i, payload);
                }
            }

            var logFiles = Directory.GetFiles(logDir, "app-*.log");
            logFiles.Length.Should().BeGreaterThan(1, "rollOnFileSizeLimit must roll onto sequence files when the size limit is reached");
            logFiles.Length.Should().BeLessThanOrEqualTo(maxFiles, "retainedFileCountLimit must bound the number of log files");
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }

    /// <summary>
    /// Production logger configuration removes log files older than the configured retention age.
    /// </summary>
    [Fact]
    public void CreateLoggerConfiguration_ShouldRemoveExpiredFilesByAge()
    {
        var logDir = CreateTempLogDirectory();
        try
        {
            var today = DateTime.Now;
            var expiredFile = Path.Combine(logDir, $"app-{today.AddDays(-10):yyyyMMdd}.log");
            var freshFile = Path.Combine(logDir, $"app-{today.AddDays(-2):yyyyMMdd}.log");
            File.WriteAllText(expiredFile, "expired");
            File.WriteAllText(freshFile, "fresh");

            using (var logger = LoggingExtensions.CreateLoggerConfiguration(logDir).CreateLogger())
            {
                logger.Information("Trigger age-based retention");
            }

            File.Exists(expiredFile).Should().BeFalse("files older than 7 days must be removed");
            File.Exists(freshFile).Should().BeTrue("files within the 7-day retention window must be kept");
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }

    /// <summary>
    /// Central Serilog redaction masks sensitive property names while keeping operational properties intact.
    /// </summary>
    [Fact]
    public void CreateLoggerConfiguration_ShouldRedactSensitivePropertiesAndPreserveSafeProperties()
    {
        var logDir = CreateTempLogDirectory();
        try
        {
            const string secretPassword = "SuperSecretPassword!987";
            const string secretToken = "session-token-xyz-999";
            const string secretApiKey = "custom-api-key-12345";
            const string secretPat = "pat-value-secret-777";
            const string secretConnStr = "Data Source=/srv/rezepte/rezepte.db;Password=dbsecret";

            using (var logger = LoggingExtensions.CreateLoggerConfiguration(logDir).CreateLogger())
            {
                logger.Information(
                    "Auth event password={Password} token={AccessToken} apiKey={ApiKey} pat={Pat} conn={ConnectionString} path={Path} pathBase={PathBase} adminId={AdminId}",
                    secretPassword,
                    secretToken,
                    secretApiKey,
                    secretPat,
                    secretConnStr,
                    "/api/cookbooks",
                    "/rezepte",
                    "admin-42");
            }

            var content = ReadAllLogText(logDir);
            content.Should().NotContain(secretPassword);
            content.Should().NotContain(secretToken);
            content.Should().NotContain(secretApiKey);
            content.Should().NotContain(secretPat);
            content.Should().NotContain(secretConnStr);
            content.Should().Contain(LogRedaction.RedactedValue);
            content.Should().Contain("/api/cookbooks");
            content.Should().Contain("/rezepte");
            content.Should().Contain("admin-42");
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }

    /// <summary>
    /// Central Serilog redaction masks secret patterns embedded in non-sensitive string properties
    /// as well as nested structured objects and dictionaries.
    /// </summary>
    [Fact]
    public void CreateLoggerConfiguration_ShouldRedactSecretPatternsAndNestedStructures()
    {
        var logDir = CreateTempLogDirectory();
        try
        {
            const string jwt = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJhZG1pbi0xIiwicm9sZSI6IkFkbWluIn0.signaturePayload123456";
            const string githubPat = "ghp_1234567890abcdefghijklmnopqrstuv";
            const string googleKey = "AIzaSyDummyKeyValueForRedactionTests12345";
            const string nestedSecret = "nested-secret-value-42";

            using (var logger = LoggingExtensions.CreateLoggerConfiguration(logDir).CreateLogger())
            {
                logger.Information(
                    "Upstream details={Details} payload={@Payload} dict={@Metadata}",
                    $"Header Bearer {jwt}, pat={githubPat}, gkey={googleKey}, url=/api/share/shareSecret99/image/1?token=inlineTok",
                    new { SafeField = "visible-value", Secret = nestedSecret },
                    new Dictionary<string, string>
                    {
                        ["Authorization"] = $"Bearer {jwt}",
                        ["SafeKey"] = "safe-val"
                    });
            }

            var content = ReadAllLogText(logDir);
            content.Should().NotContain(jwt);
            content.Should().NotContain(githubPat);
            content.Should().NotContain(googleKey);
            content.Should().NotContain("shareSecret99");
            content.Should().NotContain("inlineTok");
            content.Should().NotContain(nestedSecret);
            content.Should().Contain("visible-value");
            content.Should().Contain("safe-val");
            content.Should().Contain("/api/share/[REDACTED]/image/1");
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }

    /// <summary>
    /// RequestLoggingMiddleware sanitizes share tokens in paths and sensitive query parameters
    /// before emitting log entries while preserving non-sensitive query parameters.
    /// </summary>
    [Fact]
    public async Task RequestLoggingMiddleware_ShouldSanitizeShareTokenAndSensitiveQueryParams()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(_ => Task.CompletedTask, logger);

        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("rezepte.example.com");
        context.Request.Path = "/api/share/very-secret-share-token/image/42";
        context.Request.QueryString = new QueryString("?token=super-secret-query-token&includePdf=true");
        context.Response.StatusCode = StatusCodes.Status200OK;

        await middleware.InvokeAsync(context);

        logger.Messages.Should().HaveCount(2);
        foreach (var message in logger.Messages)
        {
            message.Should().NotContain("very-secret-share-token");
            message.Should().NotContain("super-secret-query-token");
            message.Should().Contain("/api/share/[REDACTED]/image/42");
            message.Should().Contain("token=[REDACTED]");
            message.Should().Contain("includePdf=true");
        }
    }

    /// <summary>
    /// RequestLoggingMiddleware escapes CR/LF and other control characters in decoded query values
    /// and paths so callers cannot forge additional lines in incident logs.
    /// </summary>
    [Fact]
    public async Task RequestLoggingMiddleware_ShouldEscapeLineBreaksInQueryAndPath()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(_ => Task.CompletedTask, logger);

        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("rezepte.example.com");
        context.Request.Path = new PathString("/api/recipes/line1\nforged");
        context.Request.QueryString = new QueryString("?search=pasta%0D%0A2026-12-12%20%5BERR%5D%20Forged%20line");
        context.Response.StatusCode = StatusCodes.Status200OK;

        await middleware.InvokeAsync(context);

        logger.Messages.Should().HaveCount(2);
        foreach (var message in logger.Messages)
        {
            message.Should().NotContain("\r");
            message.Should().NotContain("\n");
            message.Should().Contain("/api/recipes/line1%0Aforged");
            message.Should().Contain("search=pasta%0D%0A2026-12-12 [ERR] Forged line");
        }
    }

    /// <summary>
    /// Logging, installation, and security documentation cover retention, redaction,
    /// log file access protection, and incident-relevant alerting events.
    /// </summary>
    [Fact]
    public void Documentation_ShouldDefineRetentionRedactionAccessProtectionAndAlerting()
    {
        var loggingDoc = RepositoryPaths.ReadRepositoryFile("Docs", "help", "logging.md");
        loggingDoc.Should().Contain("10 MiB");
        loggingDoc.Should().Contain("retainedFileCountLimit: 14");
        loggingDoc.Should().Contain("140 MiB");
        loggingDoc.Should().Contain("SensitiveDataRedactionEnricher");
        loggingDoc.Should().Contain("chmod 750");
        loggingDoc.Should().Contain("chmod 640");
        loggingDoc.Should().Contain("UMask=0027");
        loggingDoc.Should().Contain("Incident-relevante Ereignisse und Alerting");
        loggingDoc.Should().Contain("status 429");
        loggingDoc.Should().Contain("Destructive restore");
        loggingDoc.Should().Contain("IntegrityFailed");

        var installDoc = RepositoryPaths.ReadRepositoryFile("Docs", "install.md");
        installDoc.Should().Contain("Log-Verzeichnis absichern");
        installDoc.Should().Contain("chmod 750 /var/www/rezepte/logs");
        installDoc.Should().Contain("UMask=0027");

        var securityDoc = RepositoryPaths.ReadRepositoryFile("Docs", "security.md");
        securityDoc.Should().Contain("Logging, Redaction und Incident-Überwachung");
        securityDoc.Should().Contain("SensitiveDataRedactionEnricher");
    }

    private static string ReadAllLogText(string logDir)
    {
        var files = Directory.GetFiles(logDir, "app-*.log");
        files.Should().NotBeEmpty();
        return string.Join(Environment.NewLine, files.Select(File.ReadAllText));
    }

    private static string CreateTempLogDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "rezepte-logging-security", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }
}
