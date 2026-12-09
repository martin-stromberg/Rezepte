using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Serilog;
using Serilog.Events;
using Xunit;

namespace Rezepte.Tests.Extensions;

/// <summary>
/// Class representing the file sink migration smoke tests.
/// </summary>
public class FileSinkMigrationSmokeTests
{
    /// <summary>
    /// Production shape should create daily rolling file.
    /// </summary>
    [Fact]
    public void ProductionShape_ShouldCreateDailyRollingFile()
    {
        var logDir = CreateTempLogDirectory();
        try
        {
            var testDate = DateTime.Now;
            using (var logger = CreateProductionShapedFileLogger(logDir))
            {
                logger.Information("smoke test daily rolling file");
            }

            var expectedFileName = $"app-{testDate:yyyyMMdd}.log";
            var expectedPath = Path.Combine(logDir, expectedFileName);
            File.Exists(expectedPath).Should().BeTrue(
                $"the file sink should create the daily rolling file '{expectedFileName}'");

            var lines = File.ReadAllLines(expectedPath);
            lines.Should().Contain(line => line.Contains("smoke test daily rolling file"));
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }

    /// <summary>
    /// Production shape should apply seven day retention.
    /// </summary>
    [Fact]
    public void ProductionShape_ShouldApplySevenDayRetention()
    {
        var logDir = CreateTempLogDirectory();
        try
        {
            var testDate = DateTime.Now;
            var expiredPath = Path.Combine(logDir, $"app-{testDate.AddDays(-10):yyyyMMdd}.log");
            var freshPath = Path.Combine(logDir, $"app-{testDate.AddDays(-3):yyyyMMdd}.log");
            File.WriteAllText(expiredPath, "expired log content");
            File.WriteAllText(freshPath, "fresh log content");

            using (var logger = CreateProductionShapedFileLogger(logDir))
            {
                logger.Information("retention trigger event");
            }

            File.Exists(expiredPath).Should().BeFalse(
                "files older than the seven day time limit should be removed when the current file is opened");
            File.Exists(freshPath).Should().BeTrue(
                "files inside the seven day time limit should be kept");

            var currentPath = Path.Combine(logDir, $"app-{testDate:yyyyMMdd}.log");
            File.Exists(currentPath).Should().BeTrue("the current daily rolling file should exist");
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }

    /// <summary>
    /// Buffered file sink should flush pending events on fatal.
    /// </summary>
    [Fact]
    public void BufferedFileSink_ShouldFlushPendingEventsOnFatal()
    {
        var logDir = CreateTempLogDirectory();
        try
        {
            var testDate = DateTime.Now;
            using var logger = CreateProductionShapedFileLogger(logDir, buffered: true);

            logger.Information("buffered information event");
            logger.Warning("buffered warning event");

            var currentPath = Path.Combine(logDir, $"app-{testDate:yyyyMMdd}.log");
            var beforeFatal = ReadAllLinesShared(currentPath);
            beforeFatal.Should().NotContain(
                line => line.Contains("buffered information event"),
                "small buffered events should not be visible before the fatal flush");

            logger.Fatal("buffered fatal event");

            var afterFatal = ReadAllLinesShared(currentPath);
            afterFatal.Should().Contain(line => line.Contains("buffered information event"));
            afterFatal.Should().Contain(line => line.Contains("buffered warning event"));
            afterFatal.Should().Contain(line => line.Contains("buffered fatal event"));
        }
        finally
        {
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }

    private static Serilog.Core.Logger CreateProductionShapedFileLogger(string logDir, bool buffered = false)
    {
        return new LoggerConfiguration()
            .MinimumLevel.Is(LogEventLevel.Information)
            .WriteTo.File(
                path: Path.Combine(logDir, "app-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: null,
                retainedFileTimeLimit: TimeSpan.FromDays(7),
                restrictedToMinimumLevel: LogEventLevel.Information,
                shared: false,
                buffered: buffered)
            .CreateLogger();
    }

    private static string[] ReadAllLinesShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);

        var lines = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        return lines.ToArray();
    }

    private static string CreateTempLogDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "rezepte-file-sink-smoke", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
