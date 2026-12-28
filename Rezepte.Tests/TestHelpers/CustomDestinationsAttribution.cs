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
/// <param name="DeletableFileNames">File names that are safe to delete because they did not exist
/// before the launch under test and their readable content names the test profile.</param>
/// <param name="ReportOnlyFileNames">File names that must only be reported, never deleted: either
/// they could not be read after the launch and their origin cannot be verified, or they existed
/// before the launch under test (in any form) yet still name the test profile afterward - a
/// pre-existing file is never deleted regardless of its later content.</param>
/// <returns>The constructed result.</returns>
public sealed record CustomDestinationsAttributedChanges(
    IReadOnlyList<string> DeletableFileNames,
    IReadOnlyList<string> ReportOnlyFileNames)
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

            foreach (var fileName in ReportOnlyFileNames)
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
    /// Attributes new or changed <c>CustomDestinations</c> files to the test's profile, split into
    /// files that are safe to delete and files that must only be reported. A file is never deleted if it
    /// existed in <paramref name="before"/> in any form, neither in
    /// <see cref="CustomDestinationsSnapshot.Entries"/> nor in
    /// <see cref="CustomDestinationsSnapshot.UnreadableFiles"/> - deletion is reserved for a file
    /// that is brand new to this run (scope exclusion: no deletion of pre-existing
    /// <c>CustomDestinations</c> files, issue #287).
    /// <see cref="CustomDestinationsAttributedChanges.DeletableFileNames"/> contains files that did
    /// not exist before, are now readable, and whose content names the profile's unique directory,
    /// which is the only basis strong enough to delete a file in a directory shared with every
    /// other application on the machine.
    /// <see cref="CustomDestinationsAttributedChanges.ReportOnlyFileNames"/> contains two kinds of
    /// files that must never be deleted but still indicate a possibly-attributed change (failing
    /// the caller's assertion): files that did not exist before and could not be read in
    /// <paramref name="after"/> (their origin cannot be verified), and files that existed before in
    /// any form, are now readable, name the profile, and differ from their own unchanged
    /// "before" entry if they had one - the plan requires catching a changed jumplist too, not only
    /// a brand-new one, but a file this run did not create is never safe to remove from a directory
    /// shared with every other application on the machine. A readable file whose entry is entirely
    /// unchanged between <paramref name="before"/> and <paramref name="after"/> is always ignored,
    /// even if it happens to name the profile, because nothing attributable to this run occurred.
    /// </summary>
    /// <param name="before">The directory's state before the launch under test.</param>
    /// <param name="after">The directory's state after the launch under test.</param>
    /// <returns>The deletable and report-only file names attributed to the test's profile.</returns>
    public static CustomDestinationsAttributedChanges FindChangesAttributedToProfile(
        CustomDestinationsSnapshot before, CustomDestinationsSnapshot after)
    {
        var deletableFileNames = new List<string>();
        var reportOnlyFileNames = new List<string>();

        foreach (var entry in after.Entries.Values)
        {
            if (!entry.ReferencesProfile)
            {
                continue;
            }

            if (before.Entries.TryGetValue(entry.FileName, out var previous) && previous == entry)
            {
                continue;
            }

            var existedBefore = before.Entries.ContainsKey(entry.FileName)
                || before.UnreadableFiles.Contains(entry.FileName);
            if (existedBefore)
            {
                reportOnlyFileNames.Add(entry.FileName);
            }
            else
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
                reportOnlyFileNames.Add(unreadableFileName);
            }
        }

        return new CustomDestinationsAttributedChanges(deletableFileNames, reportOnlyFileNames);
    }
}
