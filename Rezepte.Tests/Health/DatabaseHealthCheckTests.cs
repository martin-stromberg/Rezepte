using System.Diagnostics;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Data;
using Rezepte.Web.Extensions;
using Rezepte.Web.Health;
using Xunit;

namespace Rezepte.Tests.Health;

/// <summary>
/// Tests for the bounded readiness checks on a locked SQLite database.
/// </summary>
public sealed class DatabaseHealthCheckTests
{
    /// <summary>
    /// A database locked by another connection reports unhealthy within the readiness timeout
    /// instead of waiting for the default 30-second SQLite busy timeout.
    /// </summary>
    [Fact]
    public async Task CheckHealthAsync_ShouldFailWithinReadinessTimeoutWhenDatabaseIsLocked()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rezepte-health-lock-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<RezepteDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options;
        try
        {
            await using (var setup = new RezepteDbContext(options))
            {
                await setup.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
                // Rollback-journal mode: an exclusive transaction blocks readers (WAL would not).
                await setup.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=DELETE", TestContext.Current.CancellationToken);
            }

            await using var locker = new SqliteConnection($"Data Source={path};Pooling=False");
            await locker.OpenAsync(TestContext.Current.CancellationToken);
            await using (var command = locker.CreateCommand())
            {
                command.CommandText = "BEGIN EXCLUSIVE;";
                await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            }

            await using var db = new RezepteDbContext(options);
            var stopwatch = Stopwatch.StartNew();

            var result = await new DatabaseHealthCheck(db).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

            stopwatch.Stop();
            result.Status.Should().Be(HealthStatus.Unhealthy);
            stopwatch.Elapsed.Should().BeLessThan(HealthCheckExtensions.ReadinessCheckTimeout + TimeSpan.FromSeconds(5));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            TempDirectoryCleanup.DeleteFileBestEffort(path);
        }
    }
}
