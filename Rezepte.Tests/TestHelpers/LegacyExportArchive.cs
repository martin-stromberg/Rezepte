using System.IO.Compression;
using System.Text;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// Builds a backup/export ZIP in the shape produced before the <c>Email</c> column was removed
/// (commit <c>9cc7651</c>): its <c>recipes.json</c> still carries an <c>"email"</c> field on every
/// user. Used by both the export service restore tests and the browser restore tests so the legacy
/// archive shape is defined only once.
/// </summary>
public static class LegacyExportArchive
{
    /// <summary>
    /// Username of the second user in the archive. Fixed, because no test needs to choose it.
    /// </summary>
    public const string SecondUserUsername = "legacy-second-user";

    /// <summary>
    /// Id of the recipe owned by the first user in the archive.
    /// </summary>
    public const string RecipeId = "legacy-recipe-1";

    /// <summary>
    /// Title of the recipe owned by the first user in the archive.
    /// </summary>
    public const string RecipeTitle = "Omas Apfelkuchen";

    /// <summary>
    /// Builds the ZIP archive as a byte array.
    /// </summary>
    /// <param name="firstUsername">
    /// Username of the first user in the archive, who owns the one recipe. Callers that restore
    /// this archive while signed in as an administrator of that name can use this to verify that
    /// the existing administrator is matched by username (and the import of that user is skipped)
    /// rather than creating a duplicate account.
    /// </param>
    /// <returns>The ZIP archive bytes, containing a single <c>recipes.json</c> entry.</returns>
    public static byte[] CreateZipBytes(string firstUsername = "legacy-first-user")
    {
        var json = BuildRecipesJson(firstUsername);
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry("recipes.json");
            using var entryStream = entry.Open();
            var bytes = Encoding.UTF8.GetBytes(json);
            entryStream.Write(bytes, 0, bytes.Length);
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Builds the ZIP archive as a seekable, readable stream positioned at its start.
    /// </summary>
    /// <param name="firstUsername">See <see cref="CreateZipBytes"/>.</param>
    /// <returns>A new <see cref="MemoryStream"/> containing the ZIP archive.</returns>
    public static MemoryStream CreateZipStream(string firstUsername = "legacy-first-user")
        => new(CreateZipBytes(firstUsername));

    private static string BuildRecipesJson(string firstUsername) => $$"""
        {
            "formatVersion": "1.0",
            "exportedAt": "2026-01-01T00:00:00Z",
            "cookbooks": [],
            "recipes": [
                { "id": "{{RecipeId}}", "ownerId": "legacy-user-1", "title": "{{RecipeTitle}}" }
            ],
            "users": [
                { "id": "legacy-user-1", "userName": "{{firstUsername}}", "isAdmin": false, "email": "legacy-user-1@example.invalid" },
                { "id": "legacy-user-2", "userName": "{{SecondUserUsername}}", "isAdmin": false, "email": "legacy-user-2@example.invalid" }
            ]
        }
        """;
}
