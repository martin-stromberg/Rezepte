using System.Security.Cryptography;
using System.Threading;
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
public sealed class ChromiumJumpListTests
{
    private static readonly TimeSpan JumpListUpdateDelay = TimeSpan.FromSeconds(12);
    private const int MaxReadAttempts = 3;
    private static readonly TimeSpan ReadRetryDelay = TimeSpan.FromMilliseconds(50);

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

        using var playwright = await Playwright.CreateAsync();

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
                context = await ChromiumLauncher.LaunchPersistentContextAsync(playwright, userDataDir, fullChromium: true);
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
            try
            {
                foreach (var attributedChange in FindChangesAttributedToProfile(before, CaptureCustomDestinations(), profileName))
                {
                    TempDirectoryCleanup.DeleteFileBestEffort(attributedChange);
                }
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine($"Failed to clean up jumplist artifacts for this test run: {ex.Message}");
            }

            TempDirectoryCleanup.DeleteBestEffort(userDataDir);
        }
    }

    private static string GetCustomDestinationsDirectory()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Recent", "CustomDestinations");

    /// <summary>
    /// Snapshots the <c>CustomDestinations</c> directory. The directory is shared with every
    /// other application on the machine, so a file can be deleted or briefly locked by another
    /// process between enumeration and reading; such files are skipped (reported to
    /// <see cref="Console.Error"/> after a short retry for a lock) rather than failing the test
    /// with a reason unrelated to the launch standard.
    /// </summary>
    /// <returns>The directory's current entries, keyed by file name.</returns>
    private static IReadOnlyDictionary<string, CustomDestinationsEntry> CaptureCustomDestinations()
    {
        var directory = GetCustomDestinationsDirectory();
        if (!Directory.Exists(directory))
        {
            return new Dictionary<string, CustomDestinationsEntry>(StringComparer.OrdinalIgnoreCase);
        }

        var entries = new Dictionary<string, CustomDestinationsEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in Directory.EnumerateFiles(directory))
        {
            var entry = TryReadEntry(path);
            if (entry is not null)
            {
                entries[entry.FileName] = entry;
            }
        }

        return entries;
    }

    private static CustomDestinationsEntry? TryReadEntry(string path)
    {
        for (var attempt = 1; attempt <= MaxReadAttempts; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var hash = Convert.ToHexString(SHA256.HashData(stream));
                return new CustomDestinationsEntry(Path.GetFileName(path), stream.Length, File.GetLastWriteTimeUtc(path), hash);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (IOException) when (attempt < MaxReadAttempts)
            {
                Thread.Sleep(ReadRetryDelay);
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine($"Skipping '{path}': still locked by another process after {MaxReadAttempts} attempts ({ex.Message}).");
                return null;
            }
        }

        return null;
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
        try
        {
            return CustomDestinationsProfileMatcher.ContainsProfileReference(File.ReadAllBytes(path), profileName);
        }
        catch (IOException)
        {
            // The file vanished or is locked between the snapshot and this read; it cannot be
            // attributed to the profile either way, so it is treated as unrelated.
            return false;
        }
    }

    private sealed record CustomDestinationsEntry(string FileName, long Size, DateTime LastWriteTimeUtc, string Sha256);
}
