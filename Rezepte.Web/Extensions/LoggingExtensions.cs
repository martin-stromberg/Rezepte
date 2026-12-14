using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace Rezepte.Web.Extensions;

/// <summary>
/// Represents the logging extensions class.
/// </summary>
public static class LoggingExtensions
{
    /// <summary>
    /// Default maximum size per rolling log file (10 MiB).
    /// </summary>
    public const long DefaultFileSizeLimitBytes = 10L * 1024 * 1024;

    /// <summary>
    /// Default maximum number of retained rolling log files (14 files, bounding total size to 140 MiB).
    /// </summary>
    public const int DefaultRetainedFileCountLimit = 14;

    /// <summary>
    /// Default maximum retention age for rolling log files (7 days).
    /// </summary>
    public static readonly TimeSpan DefaultRetainedFileTimeLimit = TimeSpan.FromDays(7);

    /// <summary>
    /// File output template; appends trace and span id when an activity exists.
    /// </summary>
    public const string FileOutputTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{TraceContext:l}{NewLine}{Exception}";

    /// <summary>
    /// Console output template; appends trace and span id when an activity exists.
    /// </summary>
    public const string ConsoleOutputTemplate = "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{TraceContext:l}{NewLine}{Exception}";

    /// <summary>
    /// Configures Serilog for console (systemd) and rolling file logging with bounded retention
    /// and central sensitive-data redaction.
    /// - Console sink logs Errors (suitable for Linux service journalctl)
    /// - File sink logs Information+ to ./logs/app-.log (daily and size-based rolling, max 10 MiB/file,
    ///   max 14 files, max 7 days)
    /// </summary>
    /// <param name="builder">The builder parameter.</param>
    public static void ConfigureSerilog(this WebApplicationBuilder builder)
    {
        var logDir = Path.Combine(AppContext.BaseDirectory, "logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = CreateLoggerConfiguration(logDir).CreateLogger();

        builder.Host.UseSerilog(Log.Logger, dispose: true);
    }

    /// <summary>
    /// Builds the production Serilog <see cref="LoggerConfiguration"/> with bounded file retention
    /// and central sensitive-data redaction.
    /// </summary>
    /// <param name="logDirectory">The directory where rolling log files are written.</param>
    /// <param name="buffered">Whether file writes should be buffered (production uses <c>false</c>).</param>
    /// <param name="fileSizeLimitBytes">Maximum bytes per log file before rolling.</param>
    /// <param name="retainedFileCountLimit">Maximum number of retained log files.</param>
    /// <param name="retainedFileTimeLimit">Maximum age of retained log files.</param>
    /// <returns>The configured <see cref="LoggerConfiguration"/>.</returns>
    public static LoggerConfiguration CreateLoggerConfiguration(
        string logDirectory,
        bool buffered = false,
        long fileSizeLimitBytes = DefaultFileSizeLimitBytes,
        int retainedFileCountLimit = DefaultRetainedFileCountLimit,
        TimeSpan? retainedFileTimeLimit = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);

        var levelSwitch = new Serilog.Core.LoggingLevelSwitch(LogEventLevel.Information);

        return new LoggerConfiguration()
            .MinimumLevel.ControlledBy(levelSwitch)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "Rezepte")
            .Enrich.With<SensitiveDataRedactionEnricher>()
            .Enrich.With<TraceContextEnricher>()
            // Console: only errors for systemd/journalctl
            .WriteTo.Console(restrictedToMinimumLevel: LogEventLevel.Error, outputTemplate: ConsoleOutputTemplate)
            // File: daily + size-bounded rolling with count and age retention, non-shared and non-buffered
            .WriteTo.File(
                path: Path.Combine(logDirectory, "app-.log"),
                outputTemplate: FileOutputTemplate,
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: fileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: retainedFileCountLimit,
                retainedFileTimeLimit: retainedFileTimeLimit ?? DefaultRetainedFileTimeLimit,
                restrictedToMinimumLevel: LogEventLevel.Information,
                shared: false,
                buffered: buffered);
    }
}
