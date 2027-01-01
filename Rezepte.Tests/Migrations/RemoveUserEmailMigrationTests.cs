using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Rezepte.Web.Data;
using Xunit;

namespace Rezepte.Tests.Migrations;

/// <summary>
/// Tests for the <c>RemoveUserEmail</c> migration, which drops the <c>Email</c> column and its
/// index from the <c>Users</c> table while keeping all other user, recipe and cookbook data intact.
/// </summary>
public sealed class RemoveUserEmailMigrationTests
{
    private const string BaselineMigration = "20261213163300_AddUserSecurityVersion";

    /// <summary>
    /// Migrating an existing database removes the Email column and its index, while keeping
    /// all other user data, the unique username index, and unrelated recipe/cookbook data intact.
    /// </summary>
    [Fact]
    public async Task Migration_ShouldRemoveEmailAndKeepUserData()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<RezepteDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new RezepteDbContext(options);

        db.Database.GetMigrations().Should().Contain("20261228174039_RemoveUserEmail");

        await db.Database.MigrateAsync(BaselineMigration);

        var columnsBefore = await GetColumnsAsync(connection, "Users");
        columnsBefore.Should().Contain("Email");
        var indexesBefore = await GetIndexesAsync(connection, "Users");
        indexesBefore.Should().Contain("IX_Users_Email");

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                INSERT INTO Users (Id, Username, Email, PasswordHash, IsAdmin, CreatedAt, SecurityVersion)
                VALUES
                    ('user-with-email', 'alice', 'alice@example.test', 'hash-alice', 1, '2026-01-01 00:00:00', 2),
                    ('user-without-email', 'bob', '', 'hash-bob', 0, '2026-01-02 00:00:00', 5);
                INSERT INTO Cookbooks (Id, UserId, Name, CreatedAt, OrderIndex)
                VALUES ('cookbook-1', 'user-with-email', 'Alice''s Cookbook', '2026-01-01 00:00:00', 0);
                INSERT INTO Recipes (Id, UserId, Title, CreatedAt)
                VALUES ('recipe-1', 'user-with-email', 'Alice''s Recipe', '2026-01-01 00:00:00');
                """;
            await command.ExecuteNonQueryAsync();
        }

        await db.Database.MigrateAsync();

        var columnsAfter = await GetColumnsAsync(connection, "Users");
        columnsAfter.Should().NotContain("Email");
        columnsAfter.Should().Contain(["Id", "Username", "PasswordHash", "IsAdmin", "CreatedAt", "SecurityVersion"]);

        var indexesAfter = await GetIndexesAsync(connection, "Users");
        indexesAfter.Should().NotContain("IX_Users_Email");

        var uniqueUsernameIndex = await GetIndexInfoAsync(connection, "Users", "Username");
        uniqueUsernameIndex.IsUnique.Should().BeTrue();

        var users = await ReadUsersAsync(connection);
        users.Should().HaveCount(2);
        var alice = users.Single(u => u.Id == "user-with-email");
        alice.Username.Should().Be("alice");
        alice.PasswordHash.Should().Be("hash-alice");
        alice.IsAdmin.Should().BeTrue();
        alice.SecurityVersion.Should().Be(2);
        alice.CreatedAt.Should().Be(new DateTime(2026, 1, 1, 0, 0, 0));
        var bob = users.Single(u => u.Id == "user-without-email");
        bob.Username.Should().Be("bob");
        bob.PasswordHash.Should().Be("hash-bob");
        bob.IsAdmin.Should().BeFalse();
        bob.SecurityVersion.Should().Be(5);
        bob.CreatedAt.Should().Be(new DateTime(2026, 1, 2, 0, 0, 0));

        await using var countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT (SELECT COUNT(*) FROM Cookbooks WHERE Id = 'cookbook-1'), (SELECT COUNT(*) FROM Recipes WHERE Id = 'recipe-1');";
        await using var reader = await countCommand.ExecuteReaderAsync();
        await reader.ReadAsync();
        reader.GetInt32(0).Should().Be(1);
        reader.GetInt32(1).Should().Be(1);
    }

    /// <summary>
    /// Rolling back the migration re-creates the Email column (empty, not null) and its index, and
    /// backfills every pre-existing row (which had no Email column at all) with the empty default
    /// rather than leaving it null or some other placeholder.
    /// </summary>
    [Fact]
    public async Task Migration_Down_ShouldRestoreEmptyColumn()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<RezepteDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new RezepteDbContext(options);
        await db.Database.MigrateAsync();

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                INSERT INTO Users (Id, Username, PasswordHash, IsAdmin, CreatedAt, SecurityVersion)
                VALUES
                    ('user-after-removal-1', 'carol', 'hash-carol', 0, '2026-01-03 00:00:00', 0),
                    ('user-after-removal-2', 'dave', 'hash-dave', 1, '2026-01-04 00:00:00', 1);
                """;
            await command.ExecuteNonQueryAsync();
        }

        await db.Database.MigrateAsync(BaselineMigration);

        var columns = await GetColumnsAsync(connection, "Users");
        columns.Should().Contain("Email");
        var indexes = await GetIndexesAsync(connection, "Users");
        indexes.Should().Contain("IX_Users_Email");

        await using var emailCommand = connection.CreateCommand();
        emailCommand.CommandText = "SELECT Email FROM Users;";
        await using var reader = await emailCommand.ExecuteReaderAsync();
        var emails = new List<string?>();
        while (await reader.ReadAsync())
        {
            emails.Add(reader.IsDBNull(0) ? null : reader.GetString(0));
        }

        emails.Should().HaveCount(2);
        emails.Should().OnlyContain(email => email == string.Empty);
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

    private static async Task<HashSet<string>> GetIndexesAsync(SqliteConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA index_list('{table}');";

        await using var reader = await command.ExecuteReaderAsync();
        var indexes = new HashSet<string>(StringComparer.Ordinal);

        while (await reader.ReadAsync())
        {
            indexes.Add(reader.GetString(1));
        }

        return indexes;
    }

    private static async Task<(bool IsUnique, string Name)> GetIndexInfoAsync(SqliteConnection connection, string table, string column)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA index_list('{table}');";

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var indexName = reader.GetString(1);
            var isUnique = reader.GetInt32(2) == 1;
            if (await IndexCoversColumnAsync(connection, indexName, column))
            {
                return (isUnique, indexName);
            }
        }

        return (false, string.Empty);
    }

    private static async Task<bool> IndexCoversColumnAsync(SqliteConnection connection, string indexName, string column)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA index_info('{indexName}');";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(2), column, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<List<UserRow>> ReadUsersAsync(SqliteConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Username, PasswordHash, IsAdmin, SecurityVersion, CreatedAt FROM Users;";
        await using var reader = await command.ExecuteReaderAsync();
        var users = new List<UserRow>();
        while (await reader.ReadAsync())
        {
            users.Add(new UserRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt64(3) == 1,
                reader.GetInt32(4),
                reader.GetDateTime(5)));
        }

        return users;
    }

    private sealed record UserRow(string Id, string Username, string PasswordHash, bool IsAdmin, int SecurityVersion, DateTime CreatedAt);
}
