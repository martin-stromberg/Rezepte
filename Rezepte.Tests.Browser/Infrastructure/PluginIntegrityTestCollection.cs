using Xunit;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Shares one <see cref="PlaywrightBrowserFixture"/> and one <see cref="PluginIntegrityAppFixture"/>
/// across the plugin integrity browser tests. A separate collection is required because the
/// fixture adds manipulated plugin directories to the shared publish directory and persists
/// approval state, neither of which may leak into other browser tests.
/// </summary>
[CollectionDefinition(Name)]
public sealed class PluginIntegrityTestCollection : ICollectionFixture<PlaywrightBrowserFixture>, ICollectionFixture<PluginIntegrityAppFixture>
{
    /// <summary>
    /// The collection name used by xUnit's <see cref="CollectionDefinitionAttribute"/>.
    /// </summary>
    public const string Name = "Rezepte Plugin Integrity Browser Tests";
}
