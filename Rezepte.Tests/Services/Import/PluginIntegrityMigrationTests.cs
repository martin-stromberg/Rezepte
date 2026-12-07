using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Rezepte.Web.Data;
using Xunit;

namespace Rezepte.Tests.Services.Import;

/// <summary>
/// Tests for the plugin integrity schema migration adding hash columns to
/// <c>PluginSourceReleases</c> and integrity failure columns to <c>PluginSettings</c>.
/// </summary>
public sealed class PluginIntegrityMigrationTests
{
    /// <summary>
    /// Migrations should add integrity columns to plugin source releases and plugin settings.
    /// </summary>
    [Fact]
    public async Task Migrations_ShouldAddIntegrityColumnsToPluginSourceReleasesAndPluginSettings()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<RezepteDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new RezepteDbContext(options);

        db.Database.GetMigrations()
            .Should()
            .Contain("20261201050712_AddPluginIntegritySchema");

        await db.Database.MigrateAsync("20261116215435_AddRecipeShareLinks");

        var releaseColumnsBefore = await GetColumnsAsync(connection, "PluginSourceReleases");
        releaseColumnsBefore.Should().NotContain("AssetSha256");
        releaseColumnsBefore.Should().NotContain("ManifestSha256");
        var settingColumnsBefore = await GetColumnsAsync(connection, "PluginSettings");
        settingColumnsBefore.Should().NotContain(["IntegrityFailure", "IntegrityArtifactPath", "IntegrityManifestSha256"]);

        await db.Database.MigrateAsync();

        var releaseColumnsAfter = await GetColumnsAsync(connection, "PluginSourceReleases");
        releaseColumnsAfter.Should().Contain(["AssetSha256", "ManifestSha256"]);
        var settingColumnsAfter = await GetColumnsAsync(connection, "PluginSettings");
        settingColumnsAfter.Should().Contain(["IntegrityFailure", "IntegrityArtifactPath", "IntegrityManifestSha256"]);
    }

    private static async Task<HashSet<string>> GetColumnsAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info('{table}');";

        await using var reader = await command.ExecuteReaderAsync();
        var columns = new HashSet<string>(StringComparer.Ordinal);

        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(1));
        }

        return columns;
    }
}
