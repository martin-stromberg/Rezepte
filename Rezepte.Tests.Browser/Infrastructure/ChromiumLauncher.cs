using Microsoft.Playwright;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// The single .NET entry point for starting Chromium. Centralizing the launch arguments here,
/// instead of calling <see cref="IBrowserType.LaunchAsync"/> at each call site, avoids starting a
/// user-profile-backed Chromium without the switch that keeps Windows from writing jumplist
/// artifacts (<c>%AppData%\Microsoft\Windows\Recent\CustomDestinations</c>) for the started
/// process (issue #287).
/// </summary>
/// <remarks>
/// <para>
/// Evidence for <c>--test-type</c>: in Chromium's source, <c>JumpListUpdater::IsEnabled()</c>
/// (<c>chrome/browser/win/jumplist_updater.cc</c>) returns <see langword="false"/> whenever
/// <c>switches::kTestType</c> is set, for both Chromium revisions this repository's Playwright
/// packages install (1255 for Microsoft.Playwright 1.65.2, 1234 for the npm package 1.62.0 used
/// by <c>scripts/screenshots</c>).
/// </para>
/// <para>
/// <c>--disable-custom-jumplist</c>, the switch originally proposed for issue #287, was rejected:
/// it does not occur anywhere in either revision's Chromium or headless-shell binary, so it has no
/// effect on the builds actually in use (confirmed by a binary string search; see
/// <c>Docs/testing.md</c> for the verification result).
/// </para>
/// </remarks>
internal static class ChromiumLauncher
{
    /// <summary>
    /// The arguments passed to every Chromium start. Equal to the argument list in
    /// <c>scripts/screenshots/chromium-launcher.js</c>, enforced by <c>ChromiumLaunchGuardTests</c>.
    /// </summary>
    internal static readonly IReadOnlyList<string> Args = ["--test-type"];

    /// <summary>
    /// Launches headless Chromium for the browser test fixture.
    /// </summary>
    /// <param name="playwright">The Playwright instance.</param>
    /// <returns>The launched browser.</returns>
    internal static Task<IBrowser> LaunchAsync(IPlaywright playwright)
    {
        return playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = Args.ToList()
        });
    }

    /// <summary>
    /// Launches Chromium with a persistent user-data directory, the launch mode that writes
    /// jumplist artifacts for a regular profile. Passing <paramref name="fullChromium"/> selects
    /// the new headless mode of the full Chromium build (<c>channel: "chromium"</c>) instead of
    /// the default headless-shell build, which does not contain the jumplist code at all.
    /// </summary>
    /// <param name="playwright">The Playwright instance.</param>
    /// <param name="userDataDir">The persistent user-data directory.</param>
    /// <param name="fullChromium">Whether to start the full Chromium build in its new headless mode.</param>
    /// <returns>The launched persistent browser context.</returns>
    internal static Task<IBrowserContext> LaunchPersistentContextAsync(IPlaywright playwright, string userDataDir, bool fullChromium)
    {
        return playwright.Chromium.LaunchPersistentContextAsync(userDataDir, new BrowserTypeLaunchPersistentContextOptions
        {
            Headless = true,
            Channel = fullChromium ? "chromium" : null,
            Args = Args.ToList()
        });
    }
}
