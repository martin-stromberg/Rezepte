using System.Text.RegularExpressions;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Components;

/// <summary>
/// Timezone-independent regression guard for the already-local <c>Occurrence</c> re-shift bug
/// fixed in Calendar.razor and ScheduledRecipes.razor (commits 3b245a3, d31eec3): a redundant
/// <c>.ToLocalTime()</c>/<c>.ToUniversalTime()</c> call on a value that is already a naive local
/// wall-clock <see cref="System.DateTime"/> shifts it by the machine's UTC offset. The end-to-end
/// bUnit tests in <see cref="CalendarPageDateTimeTests"/> and
/// <see cref="ScheduledRecipesDateTimeTests"/> only catch a regression of this call on a machine
/// whose local UTC offset is not zero; on a UTC-offset CI machine both the buggy and the fixed
/// code produce the same result. This guard instead scans the component source directly for the
/// call, so it catches a regression regardless of the CI machine's configured timezone.
/// </summary>
public sealed class CalendarOccurrenceLocalTimeGuardTests
{
    private static readonly string[] GuardedRelativePaths =
    [
        "Rezepte.Web/Components/Pages/Calendar.razor",
        "Rezepte.Web/Components/Shared/ScheduledRecipes.razor",
        "Rezepte.Web/Components/Shared/CalendarEventDialog.razor"
    ];

    // Only a whole commented-out line, not "//" wherever it occurs (a URL, or text after real
    // code on the same line), so a genuine violation sharing a line with a "//" substring is not
    // hidden from the scan. Singleline so ".*?" in the block-comment patterns can span newlines.
    private static readonly Regex LineCommentPattern = new(@"^\s*//.*$", RegexOptions.Compiled | RegexOptions.Multiline);
    private static readonly Regex RazorCommentPattern = new(@"@\*.*?\*@", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex BlockCommentPattern = new(@"/\*.*?\*/", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex ConversionCallPattern = new(
        @"\.\s*(ToLocalTime|ToUniversalTime|LocalDateTime)\b(\s*\(\s*\))?|TimeZoneInfo\s*\.\s*ConvertTimeFromUtc\s*\(",
        RegexOptions.Compiled);

    /// <summary>
    /// Neither file may call <c>.ToLocalTime()</c>, <c>.ToUniversalTime()</c>,
    /// <c>.LocalDateTime</c> or <c>TimeZoneInfo.ConvertTimeFromUtc(...)</c> anywhere in its code:
    /// all three files only ever work with the server's already-local occurrence value, so
    /// legitimately none of these conversions belong there.
    /// </summary>
    /// <param name="relativePath">The repository-relative path of the file to scan.</param>
    [Theory]
    [MemberData(nameof(GuardedFiles))]
    public void GuardedFile_ShouldNotConvertTheAlreadyLocalOccurrenceValue(string relativePath)
    {
        var source = RepositoryPaths.ReadRepositoryFile(relativePath.Split('/'));

        var matches = FindConversionCalls(source);

        matches.Should().BeEmpty(
            $"{relativePath} must not re-convert the already-local Occurrence/ScheduledFor value " +
            "via ToLocalTime(), ToUniversalTime(), LocalDateTime or TimeZoneInfo.ConvertTimeFromUtc(), " +
            "or it shifts the displayed time by the machine's UTC offset");
    }

    /// <summary>
    /// A real conversion call must still be detected when it shares a line with a "//" substring
    /// that is not a comment (e.g. inside a URL): stripping from the first "//" to the end of the
    /// line, as the pre-fix pattern did, would hide it.
    /// </summary>
    [Fact]
    public void FindConversionCalls_ShouldDetectAViolation_SharingALineWithADoubleSlashInAString()
    {
        var source = """<a href="https://example.com">@it.Occurrence.ToLocalTime()</a>""";

        var matches = FindConversionCalls(source);

        matches.Should().NotBeEmpty("the \"//\" inside the URL must not hide the real ToLocalTime() call after it");
    }

    /// <summary>
    /// A mention of a guarded call inside an actual comment (line, Razor or block) must not be
    /// reported, or the guard would produce false positives on explanatory comments.
    /// </summary>
    /// <param name="source">The source snippet to scan.</param>
    [Theory]
    [InlineData("// it.Occurrence.ToLocalTime() is intentionally not used here")]
    [InlineData("@* it.Occurrence.ToLocalTime() is intentionally not used here *@")]
    [InlineData("/* it.Occurrence.ToLocalTime() is intentionally not used here */")]
    public void FindConversionCalls_ShouldIgnoreAMentionInsideAComment(string source)
    {
        var matches = FindConversionCalls(source);

        matches.Should().BeEmpty("a call mentioned only inside a comment is not an actual violation");
    }

    private static MatchCollection FindConversionCalls(string source)
    {
        var withoutRazorComments = RazorCommentPattern.Replace(source, string.Empty);
        var withoutBlockComments = BlockCommentPattern.Replace(withoutRazorComments, string.Empty);
        var withoutLineComments = LineCommentPattern.Replace(withoutBlockComments, string.Empty);
        return ConversionCallPattern.Matches(withoutLineComments);
    }

    /// <summary>
    /// Gets the repository-relative paths of the files this guard scans.
    /// </summary>
    /// <returns>The theory data of file paths.</returns>
    public static TheoryData<string> GuardedFiles()
    {
        var data = new TheoryData<string>();
        foreach (var path in GuardedRelativePaths)
        {
            data.Add(path);
        }

        return data;
    }
}
