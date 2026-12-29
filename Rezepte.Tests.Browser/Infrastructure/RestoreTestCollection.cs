using Xunit;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Shares one <see cref="PlaywrightBrowserFixture"/> and one <see cref="RestoreTestsAppFixture"/>
/// across the legacy-export restore browser tests. A separate collection is required because
/// restoring a backup overwrites existing data, which must not affect the other browser tests
/// that share the default <see cref="BrowserTestCollection"/>.
/// </summary>
[CollectionDefinition(Name)]
public sealed class RestoreTestCollection : ICollectionFixture<PlaywrightBrowserFixture>, ICollectionFixture<RestoreTestsAppFixture>
{
    /// <summary>
    /// The collection name used by xUnit's <see cref="CollectionDefinitionAttribute"/>.
    /// </summary>
    public const string Name = "Rezepte Restore Browser Tests";
}
