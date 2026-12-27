using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Microsoft.Playwright;
using Rezepte.Tests.Browser.Infrastructure;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Browser;

/// <summary>
/// Regression test for issue #287: a full Chromium instance, started through
/// <see cref="ChromiumLauncher"/> with a persistent, non-incognito profile, must not write a
/// jumplist artifact to <c>%AppData%\Microsoft\Windows\Recent\CustomDestinations</c> for that
/// profile. Chromium delays jumplist updates by up to two seconds after the triggering change
/// (navigation, window close), so the test waits before comparing the directory's contents.
/// </summary>
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public sealed class ChromiumJumpListTests : IAsyncLifetime
{
    private static readonly TimeSpan JumpListUpdateDelay = TimeSpan.FromSeconds(12);

    private IPlaywright? _playwright;

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        _playwright?.Dispose();
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Starts the full Chromium build in its new headless mode with a persistent profile through
    /// <see cref="ChromiumLauncher.LaunchPersistentContextAsync"/>, loads a local page, and
    /// verifies that no new or changed <c>CustomDestinations</c> file is attributable to the
    /// profile's unique directory name.
    /// </summary>
    [Fact]
    public async Task LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Jumplist artifacts only exist on Windows.");

        var profileName = $"rezepte-jumplist-test-{Guid.NewGuid():N}";
        var userDataDir = Path.Combine(Path.GetTempPath(), "rezepte-jumplist-tests", profileName);
        Directory.CreateDirectory(userDataDir);

        var before = CaptureCustomDestinations();
        IReadOnlyList<string> attributedChanges;

        try
        {
            IBrowserContext context;
            try
            {
                context = await ChromiumLauncher.LaunchPersistentContextAsync(_playwright!, userDataDir, fullChromium: true);
            }
            catch (PlaywrightException ex)
            {
                Assert.Skip($"Chromium is not available: {ex.Message}");
                return;
            }

            try
            {
                var page = context.Pages.Count > 0 ? context.Pages[0] : await context.NewPageAsync();
                await page.GotoAsync($"data:text/html,<title>{profileName}</title>");
                await Task.Delay(JumpListUpdateDelay);
            }
            finally
            {
                await context.CloseAsync();
            }

            var after = CaptureCustomDestinations();
            attributedChanges = FindChangesAttributedToProfile(before, after, profileName);

            attributedChanges.Should().BeEmpty(
                "the central Chromium launch standard must prevent jumplist artifacts for this profile");
        }
        finally
        {
            foreach (var attributedChange in FindChangesAttributedToProfile(before, CaptureCustomDestinations(), profileName))
            {
                TempDirectoryCleanup.DeleteFileBestEffort(attributedChange);
            }

            TempDirectoryCleanup.DeleteBestEffort(userDataDir);
        }
    }

    private static string GetCustomDestinationsDirectory()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Recent", "CustomDestinations");

    private static IReadOnlyDictionary<string, CustomDestinationsEntry> CaptureCustomDestinations()
    {
        var directory = GetCustomDestinationsDirectory();
        if (!Directory.Exists(directory))
        {
            return new Dictionary<string, CustomDestinationsEntry>(StringComparer.OrdinalIgnoreCase);
        }

        return Directory.EnumerateFiles(directory)
            .Select(path => new CustomDestinationsEntry(
                Path.GetFileName(path),
                new FileInfo(path).Length,
                File.GetLastWriteTimeUtc(path),
                Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))))
            .ToDictionary(entry => entry.FileName, entry => entry, StringComparer.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<string> FindChangesAttributedToProfile(
        IReadOnlyDictionary<string, CustomDestinationsEntry> before,
        IReadOnlyDictionary<string, CustomDestinationsEntry> after,
        string profileName)
    {
        var directory = GetCustomDestinationsDirectory();
        return after.Values
            .Where(entry => !before.TryGetValue(entry.FileName, out var previous) || previous != entry)
            .Select(entry => Path.Combine(directory, entry.FileName))
            .Where(path => FileReferencesProfile(path, profileName))
            .ToList();
    }

    private static bool FileReferencesProfile(string path, string profileName)
    {
        var text = Encoding.Unicode.GetString(File.ReadAllBytes(path));
        return text.Contains(profileName, StringComparison.Ordinal);
    }

    private sealed record CustomDestinationsEntry(string FileName, long Size, DateTime LastWriteTimeUtc, string Sha256);
}
