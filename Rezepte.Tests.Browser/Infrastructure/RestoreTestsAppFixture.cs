namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Application fixture for the legacy-export restore browser tests. Uses the default
/// <see cref="RezepteAppFixture"/> seeding (the shared admin test user is logged in to perform
/// the restore), but its own isolated application process and database, because restoring a
/// backup overwrites existing data and would corrupt state for every other browser test sharing
/// the default <see cref="BrowserTestCollection"/>.
/// </summary>
public sealed class RestoreTestsAppFixture : RezepteAppFixture
{
}
