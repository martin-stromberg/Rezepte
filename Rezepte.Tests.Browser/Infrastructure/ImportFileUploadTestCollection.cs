using Xunit;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Shares one <see cref="PlaywrightBrowserFixture"/>, one <see cref="ImportPhotoAppFixture"/>
/// and one <see cref="PathBaseImportAppFixture"/> across the import file upload browser tests.
/// A separate collection is required because the fixtures add the test-only photo import
/// plugin to the shared publish directory, which must not leak into other browser tests, and
/// because the two import-specific application fixtures must not run against each other in
/// parallel.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ImportFileUploadTestCollection : ICollectionFixture<PlaywrightBrowserFixture>, ICollectionFixture<ImportPhotoAppFixture>, ICollectionFixture<PathBaseImportAppFixture>
{
    /// <summary>
    /// The collection name used by xUnit's <see cref="CollectionDefinitionAttribute"/>.
    /// </summary>
    public const string Name = "Rezepte Import File Upload Browser Tests";
}
