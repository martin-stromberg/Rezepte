using Rezepte.Import.Abstractions;

namespace Rezepte.Tests.PhotoImportPlugin;

/// <summary>
/// Test-only import handler that accepts PNG files by their signature, reads the stream
/// completely and produces a deterministic recipe carrying the image bytes. No OCR and no
/// external services are involved; the point is exercising transport, session handling and
/// persistence with a real binary photo upload.
/// </summary>
public sealed class PhotoImportTestHandler : IInteractiveImportHandler
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// The deterministic confirmation prompt the end-to-end tests wait for.
    /// </summary>
    public const string ConfirmationPrompt = "Import recipe from photo?";

    /// <summary>
    /// The deterministic title prefix of imported recipes the end-to-end tests assert on.
    /// The full title carries the upload file name so parallel tests in a shared database
    /// can tell their own import apart from a foreign one.
    /// </summary>
    public const string RecipeTitle = "E2E photo import recipe";

    /// <summary>
    /// Builds the deterministic recipe title for an upload file name.
    /// </summary>
    /// <param name="fileName">Name of the uploaded file.</param>
    /// <returns>The recipe title the handler produces for the file.</returns>
    public static string GetRecipeTitle(string fileName)
    {
        return $"{RecipeTitle} - {fileName}";
    }

    /// <summary>
    /// Gets or sets the identifier of the user that owns the import.
    /// </summary>
    public string UserId { private get; set; } = string.Empty;

    /// <summary>
    /// Determines whether the stream starts with the PNG signature.
    /// </summary>
    /// <param name="stream">Stream to inspect.</param>
    /// <param name="fileName">Name of the uploaded file.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the stream is a PNG image; otherwise <c>false</c>.</returns>
    public async Task<bool> CanHandleAsync(Stream stream, string fileName, CancellationToken ct = default)
    {
        if (!fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var header = new byte[PngSignature.Length];
        var read = await ReadAtLeastAsync(stream, header, header.Length, ct).ConfigureAwait(false);
        return read == header.Length && header.SequenceEqual(PngSignature);
    }

    /// <summary>
    /// Reads the PNG stream completely and returns a deterministic imported recipe with the
    /// image bytes attached.
    /// </summary>
    /// <param name="stream">Stream containing the PNG image.</param>
    /// <param name="fileName">Name of the uploaded file.</param>
    /// <param name="uri">Optional URI the data was loaded from.</param>
    /// <param name="targetCookbookId">Identifier of the cookbook to import into.</param>
    /// <param name="userId">Identifier of the user performing the import.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result of the import operation.</returns>
    public Task<ImportResult> HandleAsync(Stream stream, string fileName, string? uri, string targetCookbookId, string userId, CancellationToken ct = default)
    {
        return BuildResultAsync(stream, fileName, uri, ct);
    }

    /// <summary>
    /// Processes the PNG stream interactively, asking one deterministic confirmation before
    /// producing the recipe. Cancelling the confirmation yields a failed import result without
    /// recipes, mirroring how photo plugins treat a rejected confirmation.
    /// </summary>
    /// <param name="stream">Stream containing the PNG image.</param>
    /// <param name="fileName">Name of the uploaded file.</param>
    /// <param name="uri">Optional URI the data was loaded from.</param>
    /// <param name="targetCookbookId">Identifier of the cookbook to import into.</param>
    /// <param name="userId">Identifier of the user performing the import.</param>
    /// <param name="interaction">Interaction surface for user communication.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result of the import operation.</returns>
    public async Task<ImportResult> HandleInteractiveAsync(Stream stream, string fileName, string? uri, string targetCookbookId, string userId, IImportInteraction interaction, CancellationToken ct = default)
    {
        var confirmed = await interaction.AskForConfirmationAsync(ConfirmationPrompt, ct).ConfigureAwait(false);
        if (!confirmed)
        {
            return new ImportResult(false, "The import was cancelled by the user.", []);
        }

        return await BuildResultAsync(stream, fileName, uri, ct).ConfigureAwait(false);
    }

    private static async Task<ImportResult> BuildResultAsync(Stream stream, string fileName, string? uri, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, ct).ConfigureAwait(false);
        var imageBytes = copy.ToArray();

        if (imageBytes.Length < PngSignature.Length || !imageBytes.Take(PngSignature.Length).SequenceEqual(PngSignature))
        {
            return new ImportResult(false, "The file is not a valid PNG image.", []);
        }

        var recipe = new ImportedRecipe
        {
            Title = GetRecipeTitle(fileName),
            Description = $"Imported from photo '{fileName}' ({imageBytes.Length} bytes).",
            SourceUri = uri,
            Portions = 2,
            Ingredients =
            [
                new ImportedIngredient { Quantity = "1", Name = "Photo ingredient" }
            ],
            Steps =
            [
                new ImportedRecipeStep { Text = "Prepare the photo ingredient." }
            ],
            Images =
            [
                new ImportedImage { Data = imageBytes, ContentType = "image/png", FileName = fileName }
            ]
        };

        return new ImportResult(true, null, [], [recipe]);
    }

    private static async Task<int> ReadAtLeastAsync(Stream stream, byte[] buffer, int minimumBytes, CancellationToken ct)
    {
        var totalRead = 0;
        while (totalRead < minimumBytes)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(totalRead, buffer.Length - totalRead), ct).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            totalRead += read;
        }

        return totalRead;
    }
}
