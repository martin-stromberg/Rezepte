using System.Text;
using System.Text.RegularExpressions;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// One violation a <see cref="ChromiumLaunchScanner"/> method found in a source file's content.
/// </summary>
/// <param name="LineNumber">The 1-based line number the violation occurs on.</param>
/// <param name="Description">A human-readable description of the violation.</param>
/// <returns>The violation value.</returns>
public readonly record struct ChromiumLaunchViolation(int LineNumber, string Description);

/// <summary>
/// Detects direct, unprotected Chromium starts in C# and JavaScript/TypeScript source content,
/// as required by the central Chromium launch standard (issue #287). Kept separate from the
/// guard test itself so the detection logic is independently testable.
/// </summary>
public static class ChromiumLaunchScanner
{
    private const string CentralDotNetLauncher = "ChromiumLauncher";

    private static readonly Regex ChromiumMemberAccessPattern = new(@"\.Chromium\b", RegexOptions.Compiled);
    private static readonly Regex ForbiddenTypePattern = new(
        @"\b(IBrowserType|BrowserTypeLaunchOptions|BrowserTypeLaunchPersistentContextOptions)\b", RegexOptions.Compiled);
    private static readonly Regex LaunchCallPattern = new(
        @"(?<receiver>[A-Za-z_]\w*)[ \t]*(?:\r?\n[ \t]*)*\.[ \t]*(?:\r?\n[ \t]*)*(?<method>LaunchAsync|LaunchPersistentContextAsync)[ \t]*(?:\r?\n[ \t]*)*\(",
        RegexOptions.Compiled);
    private static readonly Regex JavaScriptPlaywrightImportPattern = new(
        @"(?:\bfrom[ \t]*|\brequire[ \t]*\([ \t]*|\bimport[ \t]*\([ \t]*)[""'](playwright|playwright-core|@playwright/test|puppeteer)[""']",
        RegexOptions.Compiled);
    private static readonly Regex DisableCustomJumplistPattern = new(
        Regex.Escape("--disable-custom-jumplist"), RegexOptions.Compiled);

    /// <summary>
    /// Finds R1/R2 violations in a C# file's content: a direct <c>IPlaywright.Chromium</c> access,
    /// a use of <c>IBrowserType</c>/<c>BrowserTypeLaunchOptions</c>/
    /// <c>BrowserTypeLaunchPersistentContextOptions</c>, or a <c>LaunchAsync</c>/
    /// <c>LaunchPersistentContextAsync</c> call on any receiver other than <c>ChromiumLauncher</c>.
    /// Call this only for files other than <c>ChromiumLauncher.cs</c> itself.
    /// </summary>
    /// <param name="content">The raw C# file content.</param>
    /// <returns>The violations found, ordered by line number.</returns>
    public static IReadOnlyList<ChromiumLaunchViolation> FindCSharpViolations(string content)
    {
        var stripped = StripCStyleComments(content);
        var violations = new List<ChromiumLaunchViolation>();

        foreach (Match match in ChromiumMemberAccessPattern.Matches(stripped))
        {
            violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), "Direct access to 'IPlaywright.Chromium' outside ChromiumLauncher."));
        }

        foreach (Match match in ForbiddenTypePattern.Matches(stripped))
        {
            violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), $"Use of '{match.Value}' outside ChromiumLauncher."));
        }

        foreach (Match match in LaunchCallPattern.Matches(stripped))
        {
            var receiver = match.Groups["receiver"].Value;
            if (receiver != CentralDotNetLauncher)
            {
                var method = match.Groups["method"].Value;
                violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), $"'{method}' called on '{receiver}' instead of '{CentralDotNetLauncher}'."));
            }
        }

        return violations.OrderBy(v => v.LineNumber).ToList();
    }

    /// <summary>
    /// Finds R3 violations in a JavaScript/TypeScript file's content: an import of <c>playwright</c>,
    /// <c>playwright-core</c>, <c>@playwright/test</c> or <c>puppeteer</c> via <c>require</c>,
    /// static <c>import</c> or dynamic <c>import()</c>. Call this only for files other than
    /// <c>chromium-launcher.js</c> itself.
    /// </summary>
    /// <param name="content">The raw JavaScript/TypeScript file content.</param>
    /// <returns>The violations found, ordered by line number.</returns>
    public static IReadOnlyList<ChromiumLaunchViolation> FindJavaScriptViolations(string content)
    {
        var stripped = StripCStyleComments(content);
        var violations = new List<ChromiumLaunchViolation>();

        foreach (Match match in JavaScriptPlaywrightImportPattern.Matches(stripped))
        {
            violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), $"Import of '{match.Groups[1].Value}' outside chromium-launcher.js."));
        }

        return violations.OrderBy(v => v.LineNumber).ToList();
    }

    /// <summary>
    /// Finds R5 violations: the known-ineffective <c>--disable-custom-jumplist</c> switch used as
    /// a start argument anywhere. Comments are ignored, matching <see cref="FindCSharpViolations"/>
    /// and <see cref="FindJavaScriptViolations"/>.
    /// </summary>
    /// <param name="content">The raw file content.</param>
    /// <returns>The violations found, ordered by line number.</returns>
    public static IReadOnlyList<ChromiumLaunchViolation> FindIneffectiveSwitchUsages(string content)
    {
        var stripped = StripCStyleComments(content);
        return DisableCustomJumplistPattern.Matches(stripped)
            .Select(match => new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), "Use of the ineffective '--disable-custom-jumplist' switch."))
            .OrderBy(v => v.LineNumber)
            .ToList();
    }

    private static int LineNumberOf(string content, int index)
    {
        var line = 1;
        for (var i = 0; i < index; i++)
        {
            if (content[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    /// <summary>
    /// Removes <c>//</c> line comments and <c>/* ... */</c> block comments, replacing their
    /// content with spaces (and preserved newlines) so matches outside comments keep their
    /// original line numbers and offsets.
    /// </summary>
    /// <param name="content">The raw file content.</param>
    /// <returns>The content with comments blanked out.</returns>
    private static string StripCStyleComments(string content)
    {
        var builder = new StringBuilder(content.Length);
        var i = 0;
        while (i < content.Length)
        {
            if (content[i] == '/' && i + 1 < content.Length && content[i + 1] == '/')
            {
                while (i < content.Length && content[i] != '\n')
                {
                    builder.Append(' ');
                    i++;
                }

                continue;
            }

            if (content[i] == '/' && i + 1 < content.Length && content[i + 1] == '*')
            {
                builder.Append("  ");
                i += 2;
                while (i < content.Length && !(content[i] == '*' && i + 1 < content.Length && content[i + 1] == '/'))
                {
                    builder.Append(content[i] == '\n' ? '\n' : ' ');
                    i++;
                }

                if (i < content.Length)
                {
                    builder.Append("  ");
                    i += 2;
                }

                continue;
            }

            builder.Append(content[i]);
            i++;
        }

        return builder.ToString();
    }
}
