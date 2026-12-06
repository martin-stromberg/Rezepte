using Rezepte.Import.Abstractions;

namespace Rezepte.Tests.PhotoImportPlugin;

/// <summary>
/// Test-only import plugin that simulates a photo import without external dependencies
/// (no OCR, no AI credentials). Used by the end-to-end import tests to exercise the full
/// upload, session and persistence chain with a real binary image file.
/// </summary>
public sealed class PhotoImportTestPlugin : IImportPlugin
{
    private static readonly Type _handlerType = typeof(PhotoImportTestHandler);

    /// <summary>
    /// Unique identifier of the plugin.
    /// </summary>
    public string Id => "e2e-photo-import";

    /// <summary>
    /// Display name shown in the user interface.
    /// </summary>
    public string DisplayName => "E2E Photo Import";

    /// <summary>
    /// Description of the plugin.
    /// </summary>
    public string? Description => "Test-only photo import plugin for end-to-end tests.";

    /// <summary>
    /// Version of the plugin.
    /// </summary>
    public string Version => "1.0.0";

    /// <summary>
    /// Type of the handler that performs the import.
    /// </summary>
    public Type HandlerType => _handlerType;
}
