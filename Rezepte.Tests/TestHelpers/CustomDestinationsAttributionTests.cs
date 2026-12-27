using FluentAssertions;
using Xunit;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// Tests for <see cref="CustomDestinationsAttribution"/>, in particular the hotfix for a
/// pre-existing, unrelated jumplist file that changes between the "before" and "after" snapshot -
/// whether by becoming briefly unreadable (locked by another application), by its content
/// changing, or by becoming readable after having been unreadable before: in every case it must
/// never be deleted, because this run did not create it, regardless of whether its content later
/// happens to name the test profile (issue #287 hotfix).
/// </summary>
public sealed class CustomDestinationsAttributionTests
{
    private static readonly DateTime SomeTimestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static CustomDestinationsEntry ReadableEntry(string fileName, bool referencesProfile, string sha256 = "hash")
        => new(
            FileName: fileName,
            Size: 1,
            LastWriteTimeUtc: SomeTimestamp,
            Sha256: sha256,
            ReferencesProfile: referencesProfile);

    private static CustomDestinationsSnapshot Snapshot(
        IEnumerable<CustomDestinationsEntry>? entries = null, IEnumerable<string>? unreadableFiles = null)
        => new(
            (entries ?? []).ToDictionary(e => e.FileName, StringComparer.OrdinalIgnoreCase),
            (unreadableFiles ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// A new, readable file whose content names the test profile is attributed as deletable.
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_NewReadableFileReferencesProfile_IsDeletable()
    {
        var before = Snapshot();
        var after = Snapshot([ReadableEntry("new.customDestinations-ms", referencesProfile: true)]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.DeletableFileNames.Should().ContainSingle().Which.Should().Be("new.customDestinations-ms");
        result.ReportOnlyFileNames.Should().BeEmpty();
    }

    /// <summary>
    /// A new, readable file whose content does not name the test profile is ignored entirely.
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_NewReadableFileDoesNotReferenceProfile_IsIgnored()
    {
        var before = Snapshot();
        var after = Snapshot([ReadableEntry("unrelated.customDestinations-ms", referencesProfile: false)]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.AllFileNames.Should().BeEmpty();
    }

    /// <summary>
    /// A readable file that is unchanged between "before" and "after" is ignored, even if its
    /// content happens to reference the profile name (e.g. a long-lived jumplist of a
    /// coincidentally similarly named, unrelated application).
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_UnchangedReadableFile_IsIgnored()
    {
        var entry = ReadableEntry("stable.customDestinations-ms", referencesProfile: true);
        var before = Snapshot([entry]);
        var after = Snapshot([entry]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.AllFileNames.Should().BeEmpty();
    }

    /// <summary>
    /// A file that is newly unreadable and did not exist in any form before is reported (so the
    /// caller's assertion fails) but is never offered up for deletion, because its content - and
    /// therefore whether it actually belongs to the test profile - cannot be verified.
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_NewUnreadableFile_IsReportedButNotDeletable()
    {
        var before = Snapshot();
        var after = Snapshot(unreadableFiles: ["locked.customDestinations-ms"]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.ReportOnlyFileNames.Should().ContainSingle().Which.Should().Be("locked.customDestinations-ms");
        result.DeletableFileNames.Should().BeEmpty();
        result.AllFileNames.Should().ContainSingle().Which.Should().Be("locked.customDestinations-ms");
    }

    /// <summary>
    /// A pre-existing, readable file that happens to be locked by an unrelated application at the
    /// time of the "after" check must not be attributed to the test profile at all: it is neither
    /// reported nor deleted. Regression test for the hotfix: the previous logic only excluded a
    /// file that was already unreadable before, so a readable-before/unreadable-after file for a
    /// completely unrelated application was wrongly attributed and then deleted.
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_PreExistingReadableFileBecomesUnreadable_IsExcludedEntirely()
    {
        var before = Snapshot([ReadableEntry("other-app.customDestinations-ms", referencesProfile: false)]);
        var after = Snapshot(unreadableFiles: ["other-app.customDestinations-ms"]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.AllFileNames.Should().BeEmpty();
    }

    /// <summary>
    /// A file that was already unreadable before the run and stays unreadable is excluded
    /// entirely, since it clearly predates the test and is unrelated to it.
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_PreExistingUnreadableFileStaysUnreadable_IsExcludedEntirely()
    {
        var before = Snapshot(unreadableFiles: ["other-app.customDestinations-ms"]);
        var after = Snapshot(unreadableFiles: ["other-app.customDestinations-ms"]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.AllFileNames.Should().BeEmpty();
    }

    /// <summary>
    /// A pre-existing, readable file that changes and now references the test profile is reported
    /// (so the caller's assertion fails, per the plan's "no new or changed jumplist" requirement)
    /// but is never deletable, because it already existed before the run in a readable form and a
    /// file this run did not create is never safe to remove from a directory shared with every
    /// other application on the machine. Regression test: an earlier version of the hotfix skipped
    /// such a file entirely (neither reported nor deleted) once it existed before in any form,
    /// which silently hid a real change; an even earlier version deleted it outright.
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_PreExistingReadableFileChangesToReferenceProfile_IsReportedButNotDeletable()
    {
        var before = Snapshot([ReadableEntry("other-app.customDestinations-ms", referencesProfile: false, sha256: "before-hash")]);
        var after = Snapshot([ReadableEntry("other-app.customDestinations-ms", referencesProfile: true, sha256: "after-hash")]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.ReportOnlyFileNames.Should().ContainSingle().Which.Should().Be("other-app.customDestinations-ms");
        result.DeletableFileNames.Should().BeEmpty();
        result.AllFileNames.Should().ContainSingle().Which.Should().Be("other-app.customDestinations-ms");
    }

    /// <summary>
    /// A pre-existing file that was unreadable before the run and becomes readable, now
    /// referencing the test profile, is reported but never deletable - it already existed before
    /// the run, just in an unreadable form, so it is never safe to remove even though its content
    /// now matches the profile. Regression test: an earlier version of the hotfix skipped such a
    /// file entirely once it existed before in any form, which silently hid a real change; an even
    /// earlier version checked prior existence only for files that stayed unreadable in "after" and
    /// deleted this case outright.
    /// </summary>
    [Fact]
    public void FindChangesAttributedToProfile_PreExistingUnreadableFileBecomesReadableReferencingProfile_IsReportedButNotDeletable()
    {
        var before = Snapshot(unreadableFiles: ["other-app.customDestinations-ms"]);
        var after = Snapshot([ReadableEntry("other-app.customDestinations-ms", referencesProfile: true)]);

        var result = CustomDestinationsAttribution.FindChangesAttributedToProfile(before, after);

        result.ReportOnlyFileNames.Should().ContainSingle().Which.Should().Be("other-app.customDestinations-ms");
        result.DeletableFileNames.Should().BeEmpty();
        result.AllFileNames.Should().ContainSingle().Which.Should().Be("other-app.customDestinations-ms");
    }
}
