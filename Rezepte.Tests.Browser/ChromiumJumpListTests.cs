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

        var profileName = $"rezepte-jumplist-test-{Guid.NewGuid():N}";
        var userDataDir = Path.Combine(Path.GetTempPath(), "rezepte-jumplist-tests", profileName);
        Directory.CreateDirectory(userDataDir);

        var before = CaptureCustomDestinations(profileName);

        IPlaywright? playwright = null;
        try
        {
            try
            {
                playwright = await Playwright.CreateAsync();
            }
            catch (PlaywrightException ex)
            {
                Assert.Skip($"Chromium is not available: {ex.Message}");
                return;
            }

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

            var after = CaptureCustomDestinations(profileName);
            var attributedChanges = FindChangesAttributedToProfile(before, after);

            attributedChanges.Should().BeEmpty(
                "the central Chromium launch standard must prevent jumplist artifacts for this profile");
        }
        finally
        {
            try
            {
                var afterCleanup = CaptureCustomDestinations(profileName);
                foreach (var attributedChange in FindChangesAttributedToProfile(before, afterCleanup))
                {
                    TempDirectoryCleanup.DeleteFileBestEffort(attributedChange);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Failed to clean up jumplist artifacts for this test run: {ex.Message}");
            }
            finally
            {
                playwright?.Dispose();
                TempDirectoryCleanup.DeleteBestEffort(userDataDir);
            }
        }
    }

    private static string GetCustomDestinationsDirectory()
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Windows", "Recent", "CustomDestinations");

    /// <summary>
    /// Snapshots the <c>CustomDestinations</c> directory. The directory is shared with every
    /// other application on the machine, so a file can be deleted between enumeration and reading;
    /// such files are treated as absent. A file that still exists but could not be read after a
    /// short retry (locked for writing, access denied) is reported separately in
    /// <see cref="CaptureResult.UnreadableFiles"/> instead of being dropped from the comparison,
    /// so a newly written but still-locked jumplist is never silently treated as "no file"
    /// (issue #287 review finding).
    /// </summary>
    /// <param name="profileName">The profile directory name to check each file's content against.</param>
    /// <returns>The directory's current entries, keyed by file name, and the names of files that
    /// exist but could not be read.</returns>
    private static CaptureResult CaptureCustomDestinations(string profileName)
    {
        var directory = GetCustomDestinationsDirectory();
        var entries = new Dictionary<string, CustomDestinationsEntry>(StringComparer.OrdinalIgnoreCase);
        var unreadableFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(directory))
        {
            return new CaptureResult(entries, unreadableFiles);
        }

        foreach (var path in Directory.EnumerateFiles(directory))
        {
            var entry = TryReadEntry(path, profileName);
            if (entry is not null)
            {
                entries[entry.FileName] = entry;
            }
            else if (File.Exists(path))
            {
                unreadableFiles.Add(Path.GetFileName(path));
            }
        }

        return new CaptureResult(entries, unreadableFiles);
    }

    /// <summary>
    /// Reads a file's content once and derives both its hash and whether it references
    /// <paramref name="profileName"/> from that same content, so a file that briefly becomes
    /// unreadable between two separate reads can no longer be silently treated as unrelated to the
    /// profile (issue #287 review finding).
    /// </summary>
    /// <param name="path">The full path of the file to read.</param>
    /// <param name="profileName">The profile directory name to check the file's content against.</param>
    /// <returns>The file's entry, or <see langword="null"/> if it vanished or could not be read
    /// after <see cref="MaxReadAttempts"/> attempts.</returns>
    private static CustomDestinationsEntry? TryReadEntry(string path, string profileName)
    {
        for (var attempt = 1; attempt <= MaxReadAttempts; attempt++)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var content = new byte[stream.Length];
                stream.ReadExactly(content);

                var hash = Convert.ToHexString(SHA256.HashData(content));
                var referencesProfile = CustomDestinationsProfileMatcher.ContainsProfileReference(content, profileName);
                return new CustomDestinationsEntry(Path.GetFileName(path), content.LongLength, File.GetLastWriteTimeUtc(path), hash, referencesProfile);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException) && attempt < MaxReadAttempts)
            {
                Thread.Sleep(ReadRetryDelay);
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine($"Skipping '{path}': still locked by another process after {MaxReadAttempts} attempts ({ex.Message}).");
                return null;
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.Error.WriteLine($"Skipping '{path}': access denied after {MaxReadAttempts} attempts ({ex.Message}).");
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// Attributes new or changed <c>CustomDestinations</c> files to the test's profile. A file
    /// that exists but could not be read in <paramref name="after"/> is attributed unless it was
    /// already unreadable with the same name in <paramref name="before"/>, so a newly written but
    /// still-locked jumplist for this profile fails the test instead of being ignored.
    /// </summary>
    /// <param name="before">The directory's state before the launch under test.</param>
    /// <param name="after">The directory's state after the launch under test.</param>
    /// <returns>The full paths of files attributed to the test's profile.</returns>
    private static IReadOnlyList<string> FindChangesAttributedToProfile(CaptureResult before, CaptureResult after)
    {
        var directory = GetCustomDestinationsDirectory();
        var changes = new List<string>();

        foreach (var entry in after.Entries.Values)
        {
            if (before.Entries.TryGetValue(entry.FileName, out var previous) && previous == entry)
            {
                continue;
            }

            if (entry.ReferencesProfile)
            {
                changes.Add(Path.Combine(directory, entry.FileName));
            }
        }

        foreach (var unreadableFileName in after.UnreadableFiles)
        {
            if (!before.UnreadableFiles.Contains(unreadableFileName))
            {
                changes.Add(Path.Combine(directory, unreadableFileName));
            }
        }

        return changes;
    }

    private sealed record CaptureResult(
        IReadOnlyDictionary<string, CustomDestinationsEntry> Entries,
        IReadOnlySet<string> UnreadableFiles);

    private sealed record CustomDestinationsEntry(
        string FileName,
        long Size,
        DateTime LastWriteTimeUtc,
        string Sha256,
        bool ReferencesProfile);
}
