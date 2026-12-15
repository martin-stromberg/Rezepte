using System.Diagnostics;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Extensions;
using Xunit;

namespace Rezepte.Tests.Extensions;

/// <summary>
/// Tests for TraceId/SpanId correlation in the file log (issue #273).
/// </summary>
public sealed class TraceContextLoggingTests
{
    /// <summary>
    /// Events written inside an activity carry its trace and span id; events outside keep the previous format.
    /// </summary>
    [Fact]
    public void FileLog_ShouldAppendTraceContextOnlyWhenActivityExists()
    {
        var logDir = Path.Combine(Path.GetTempPath(), "rezepte-trace-context", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(logDir);
        var previous = Activity.Current;
        try
        {
            string traceId;
            string spanId;
            using (var logger = LoggingExtensions.CreateLoggerConfiguration(logDir).CreateLogger())
            {
                Activity.Current = null;
                logger.Information("Without activity");

                using var activity = new Activity("test").SetIdFormat(ActivityIdFormat.W3C).Start();
                traceId = activity.TraceId.ToHexString();
                spanId = activity.SpanId.ToHexString();
                logger.Information("With activity");
            }

            var lines = Directory.GetFiles(logDir, "app-*.log").SelectMany(File.ReadAllLines).ToList();
            lines.Should().ContainSingle(l => l.EndsWith("Without activity", StringComparison.Ordinal));
            lines.Should().ContainSingle(l => l.EndsWith($"With activity TraceId={traceId} SpanId={spanId}", StringComparison.Ordinal));
        }
        finally
        {
            Activity.Current = previous;
            TempDirectoryCleanup.DeleteBestEffort(logDir);
        }
    }
}
