namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// A single <c>CustomDestinations</c> jumplist file as read at one point in time.
/// </summary>
/// <param name="FileName">The file's name within the <c>CustomDestinations</c> directory.</param>
/// <param name="Size">The file's content length in bytes.</param>
/// <param name="LastWriteTimeUtc">The file's last write time.</param>
/// <param name="Sha256">The hex-encoded SHA-256 hash of the file's content.</param>
/// <param name="ReferencesProfile">Whether the file's content names the profile directory this
/// entry was read for.</param>
/// <returns>The constructed entry.</returns>
public sealed record CustomDestinationsEntry(
    string FileName,
    long Size,
    DateTime LastWriteTimeUtc,
    string Sha256,
    bool ReferencesProfile);

/// <summary>
/// A snapshot of the <c>CustomDestinations</c> directory. Files that exist but could not be read
/// are tracked separately in <paramref name="UnreadableFiles"/> instead of being dropped, so a
/// locked file is never silently treated as absent.
/// </summary>
/// <param name="Entries">The directory's readable entries, keyed by file name.</param>
/// <param name="UnreadableFiles">The names of files that exist but could not be read.</param>
/// <returns>The constructed snapshot.</returns>
public sealed record CustomDestinationsSnapshot(
    IReadOnlyDictionary<string, CustomDestinationsEntry> Entries,
    IReadOnlySet<string> UnreadableFiles);

/// <summary>
/// The result of attributing changes between two <see cref="CustomDestinationsSnapshot"/>s to a
/// test profile, split by how safe each file is to act on.
/// </summary>
/// <param name="DeletableFileNames">File names that are safe to delete because their readable
/// content names the test profile.</param>
/// <param name="UnreadableReportFileNames">File names that must only be reported, never deleted,
/// because they could not be read and their origin cannot be verified.</param>
/// <returns>The constructed result.</returns>
public sealed record CustomDestinationsAttributedChanges(
    IReadOnlyList<string> DeletableFileNames,
    IReadOnlyList<string> UnreadableReportFileNames)
{
    /// <summary>
    /// All attributed file names, both deletable and report-only.
    /// </summary>
    public IEnumerable<string> AllFileNames
    {
        get
        {
            foreach (var fileName in DeletableFileNames)
            {
                yield return fileName;
            }

            foreach (var fileName in UnreadableReportFileNames)
            {
                yield return fileName;
            }
        }
    }
}

/// <summary>
/// Pure, I/O-free logic for attributing <c>CustomDestinations</c> jumplist changes to a Playwright
/// test profile. Kept independent of the file system so the attribution rules are testable without
/// a real Windows jumplist directory (issue #287).
/// </summary>
public static class CustomDestinationsAttribution
{
    /// <summary>
    /// Attributes new <c>CustomDestinations</c> files to the test's profile, split into files that
    /// are safe to delete and files that must only be reported. A file is only ever attributed -
    /// whether as deletable or report-only - when it did not exist in <paramref name="before"/> in
    /// any form, neither in <see cref="CustomDestinationsSnapshot.Entries"/> nor in
    /// <see cref="CustomDestinationsSnapshot.UnreadableFiles"/>. A file that existed before the
    /// launch under test in any form - readable or unreadable - is always a pre-existing, unrelated
    /// file and is therefore excluded entirely, neither reported nor deleted, regardless of its
    /// state in <paramref name="after"/> (scope exclusion: no deletion of pre-existing
    /// <c>CustomDestinations</c> files, issue #287).
    /// <see cref="CustomDestinationsAttributedChanges.DeletableFileNames"/> contains files that did
    /// not exist before, are now readable, and whose content names the profile's unique directory,
    /// which is the only basis strong enough to delete a file in a directory shared with every
    /// other application on the machine.
    /// <see cref="CustomDestinationsAttributedChanges.UnreadableReportFileNames"/> contains files
    /// that did not exist before and could not be read in <paramref name="after"/>: their origin
    /// cannot be verified, so they are reported as a possibly-attributed change (failing the
    /// caller's assertion) but are never deleted.
    /// </summary>
    /// <param name="before">The directory's state before the launch under test.</param>
    /// <param name="after">The directory's state after the launch under test.</param>
    /// <returns>The deletable and report-only file names attributed to the test's profile.</returns>
    public static CustomDestinationsAttributedChanges FindChangesAttributedToProfile(
        CustomDestinationsSnapshot before, CustomDestinationsSnapshot after)
    {
        var deletableFileNames = new List<string>();
        var unreadableReportFileNames = new List<string>();

        foreach (var entry in after.Entries.Values)
        {
            var existedBefore = before.Entries.ContainsKey(entry.FileName)
                || before.UnreadableFiles.Contains(entry.FileName);
            if (existedBefore)
            {
                continue;
            }

            if (entry.ReferencesProfile)
            {
                deletableFileNames.Add(entry.FileName);
            }
        }

        foreach (var unreadableFileName in after.UnreadableFiles)
        {
            var existedBefore = before.Entries.ContainsKey(unreadableFileName)
                || before.UnreadableFiles.Contains(unreadableFileName);
            if (!existedBefore)
            {
                unreadableReportFileNames.Add(unreadableFileName);
            }
        }

        return new CustomDestinationsAttributedChanges(deletableFileNames, unreadableReportFileNames);
    }
}
