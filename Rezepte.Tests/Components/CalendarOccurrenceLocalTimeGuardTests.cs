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
        "Rezepte.Web/Components/Pages/ScheduledRecipes.razor"
    ];

    private static readonly Regex CommentPattern = new(@"//.*$", RegexOptions.Compiled | RegexOptions.Multiline);
    private static readonly Regex ConversionCallPattern = new(@"\.\s*(ToLocalTime|ToUniversalTime)\s*\(\s*\)", RegexOptions.Compiled);

    /// <summary>
    /// Neither file may call <c>.ToLocalTime()</c> or <c>.ToUniversalTime()</c> anywhere in its
    /// code: both files only ever work with the server's already-local occurrence value, so
    /// legitimately neither call belongs there.
    /// </summary>
    /// <param name="relativePath">The repository-relative path of the file to scan.</param>
    [Theory]
    [MemberData(nameof(GuardedFiles))]
    public void GuardedFile_ShouldNotConvertTheAlreadyLocalOccurrenceValue(string relativePath)
    {
        var source = RepositoryPaths.ReadRepositoryFile(relativePath.Split('/'));
        var withoutComments = CommentPattern.Replace(source, string.Empty);

        var matches = ConversionCallPattern.Matches(withoutComments);

        matches.Should().BeEmpty(
            $"{relativePath} must not re-convert the already-local Occurrence/ScheduledFor value " +
            "via ToLocalTime() or ToUniversalTime(), or it shifts the displayed time by the machine's UTC offset");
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
