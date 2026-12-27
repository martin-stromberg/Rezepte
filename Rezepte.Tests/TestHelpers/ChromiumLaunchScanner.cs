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

    // Matches every '.LaunchAsync('/'.LaunchPersistentContextAsync(' call site regardless of the
    // receiver's shape (plain identifier, indexer, call expression, null-conditional access).
    // The receiver itself is then checked by inspecting the text immediately preceding the
    // accessor (see EndsWithIdentifier), which is the only way to allow exactly "ChromiumLauncher"
    // (optionally namespace-qualified) while rejecting every other receiver, including ones the
    // regex alternative approach of enumerating receiver syntaxes would miss (an indexer such as
    // playwright["chromium"], a null-conditional browserType?., or a call result such as
    // GetBrowserType()).
    private static readonly Regex LaunchCallAccessorPattern = new(
        @"(?<accessor>\?\.|!\.|\.)[ \t]*(?:\r?\n[ \t]*)*(?<method>LaunchAsync|LaunchPersistentContextAsync)[ \t]*(?:\r?\n[ \t]*)*\(",
        RegexOptions.Compiled);

    // Package roots are listed longest-prefix-first so e.g. "playwright-core" is preferred over
    // "playwright" at the same position; a subpath suffix (e.g. "/test") is allowed on all of them.
    private static readonly Regex JavaScriptPlaywrightImportPattern = new(
        @"(?:\bfrom\b\s*|\brequire\b\s*\(\s*|\bimport\b\s*\(?\s*)[""'`](?<pkg>@playwright/test|playwright-core|playwright-chromium|playwright|puppeteer-core|puppeteer)(?:/[\w.\-]+)*[""'`]",
        RegexOptions.Compiled);
    private static readonly Regex DisableCustomJumplistPattern = new(
        Regex.Escape("--disable-custom-jumplist"), RegexOptions.Compiled);

    private static readonly Regex DotNetLaunchCallCountPattern = new(
        @"\.\s*Launch(?:PersistentContext)?Async\s*\(", RegexOptions.Compiled);
    private static readonly Regex JavaScriptLaunchCallCountPattern = new(
        @"\.\s*launch(?:PersistentContext)?\s*\(", RegexOptions.Compiled);

    /// <summary>
    /// Finds R1/R2 violations in a C# file's content: a direct <c>IPlaywright.Chromium</c> access,
    /// a use of <c>IBrowserType</c>/<c>BrowserTypeLaunchOptions</c>/
    /// <c>BrowserTypeLaunchPersistentContextOptions</c>, or a <c>LaunchAsync</c>/
    /// <c>LaunchPersistentContextAsync</c> call whose receiver is anything other than
    /// <c>ChromiumLauncher</c> (optionally namespace-qualified). Call this only for files other
    /// than <c>ChromiumLauncher.cs</c> itself.
    /// </summary>
    /// <param name="content">The raw C# file content.</param>
    /// <returns>The violations found, ordered by line number.</returns>
    public static IReadOnlyList<ChromiumLaunchViolation> FindCSharpViolations(string content)
    {
        var stripped = StripCSharpCommentsPreservingLiterals(content);
        var violations = new List<ChromiumLaunchViolation>();

        foreach (Match match in ChromiumMemberAccessPattern.Matches(stripped))
        {
            violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), "Direct access to 'IPlaywright.Chromium' outside ChromiumLauncher."));
        }

        foreach (Match match in ForbiddenTypePattern.Matches(stripped))
        {
            violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), $"Use of '{match.Value}' outside ChromiumLauncher."));
        }

        foreach (Match match in LaunchCallAccessorPattern.Matches(stripped))
        {
            var precedingText = stripped[..match.Index];
            if (!EndsWithIdentifier(precedingText, CentralDotNetLauncher))
            {
                var method = match.Groups["method"].Value;
                violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), $"'{method}' called on a receiver other than '{CentralDotNetLauncher}'."));
            }
        }

        return violations.OrderBy(v => v.LineNumber).ToList();
    }

    /// <summary>
    /// Finds R3 violations in a JavaScript/TypeScript file's content: an import of <c>playwright</c>,
    /// <c>playwright-core</c>, <c>playwright-chromium</c>, <c>@playwright/test</c> or
    /// <c>puppeteer</c>/<c>puppeteer-core</c> (and their subpaths), via <c>require</c>, static
    /// <c>import</c> (named or bare, with or without a line break before the package string),
    /// or dynamic <c>import()</c>, using single, double or backtick-delimited strings. Call this
    /// only for files other than <c>chromium-launcher.js</c> itself.
    /// </summary>
    /// <param name="content">The raw JavaScript/TypeScript file content.</param>
    /// <returns>The violations found, ordered by line number.</returns>
    public static IReadOnlyList<ChromiumLaunchViolation> FindJavaScriptViolations(string content)
    {
        var stripped = StripJavaScriptCommentsPreservingLiterals(content);
        var violations = new List<ChromiumLaunchViolation>();

        foreach (Match match in JavaScriptPlaywrightImportPattern.Matches(stripped))
        {
            violations.Add(new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), $"Import of '{match.Groups["pkg"].Value}' outside chromium-launcher.js."));
        }

        return violations.OrderBy(v => v.LineNumber).ToList();
    }

    /// <summary>
    /// Finds R5 violations: the known-ineffective <c>--disable-custom-jumplist</c> switch used as
    /// a start argument anywhere, including as a string literal passed to a launch call. Comments
    /// are ignored (so documenting, in a comment, why the switch was rejected does not trigger a
    /// false violation), but string literals are not, matching <see cref="FindCSharpViolations"/>
    /// and <see cref="FindJavaScriptViolations"/>.
    /// </summary>
    /// <param name="content">The raw file content.</param>
    /// <param name="isJavaScript">Whether <paramref name="content"/> is JavaScript/TypeScript instead of C#.</param>
    /// <returns>The violations found, ordered by line number.</returns>
    public static IReadOnlyList<ChromiumLaunchViolation> FindIneffectiveSwitchUsages(string content, bool isJavaScript)
    {
        var stripped = isJavaScript ? StripJavaScriptCommentsPreservingLiterals(content) : StripCSharpCommentsPreservingLiterals(content);
        return DisableCustomJumplistPattern.Matches(stripped)
            .Select(match => new ChromiumLaunchViolation(LineNumberOf(stripped, match.Index), "Use of the ineffective '--disable-custom-jumplist' switch."))
            .OrderBy(v => v.LineNumber)
            .ToList();
    }

    /// <summary>
    /// Counts every Chromium start call in a central launcher's own source (<c>.LaunchAsync(</c>/
    /// <c>.LaunchPersistentContextAsync(</c> in C#, <c>.launch(</c>/<c>.launchPersistentContext(</c>
    /// in JavaScript/TypeScript), regardless of the receiver's shape: a plain member access, a
    /// line break between the receiver and the dot, or a receiver held in a local variable. Comments
    /// are stripped first, so a call mentioned only in a comment is not counted (issue #287 review
    /// finding 3).
    /// </summary>
    /// <param name="content">The launcher file's raw content.</param>
    /// <param name="isJavaScript">Whether <paramref name="content"/> is JavaScript/TypeScript instead of C#.</param>
    /// <returns>The number of Chromium start calls found.</returns>
    public static int CountLaunchCalls(string content, bool isJavaScript)
    {
        var stripped = isJavaScript ? StripJavaScriptCommentsPreservingLiterals(content) : StripCSharpCommentsPreservingLiterals(content);
        var pattern = isJavaScript ? JavaScriptLaunchCallCountPattern : DotNetLaunchCallCountPattern;
        return pattern.Matches(stripped).Count;
    }

    /// <summary>
    /// Whether <paramref name="text"/> ends with the exact identifier <paramref name="identifier"/>
    /// (ignoring trailing spaces, tabs and newlines), as opposed to merely ending with it as a
    /// substring of a longer identifier (e.g. "fakeChromiumLauncher" does not count as ending with
    /// "ChromiumLauncher").
    /// </summary>
    /// <param name="text">The text preceding the call site to check.</param>
    /// <param name="identifier">The exact identifier the text must end with.</param>
    /// <returns>Whether <paramref name="text"/> ends with <paramref name="identifier"/> as a whole identifier.</returns>
    private static bool EndsWithIdentifier(string text, string identifier)
    {
        var trimmed = text.TrimEnd(' ', '\t', '\r', '\n');
        if (!trimmed.EndsWith(identifier, StringComparison.Ordinal))
        {
            return false;
        }

        var boundaryIndex = trimmed.Length - identifier.Length - 1;
        return boundaryIndex < 0 || !(char.IsLetterOrDigit(trimmed[boundaryIndex]) || trimmed[boundaryIndex] == '_');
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
    /// Removes <c>//</c> line comments and <c>/* ... */</c> block comments from C# content,
    /// replacing their text with spaces (and preserved newlines) so matches outside comments keep
    /// their original line numbers and offsets. String, verbatim, interpolated and raw string
    /// literals, and character literals, are skipped during the scan for comment starters and
    /// copied through unchanged, so a <c>/*</c> or <c>//</c> inside one (e.g. a glob pattern like
    /// <c>"**/recipes/*"</c> or a URL) does not falsely blank out the rest of the file or line.
    /// Known limitation: inside an interpolated string's <c>{ ... }</c> hole, only brace nesting is
    /// tracked; a nested string literal that itself contains an unbalanced <c>{</c> or <c>}</c>
    /// (not a realistic pattern in this repository) could end the hole early.
    /// </summary>
    /// <param name="content">The raw file content.</param>
    /// <returns>The content with comments blanked out and literals preserved.</returns>
    /// <exception cref="InvalidOperationException">A <c>/*</c> block comment is never closed.</exception>
    private static string StripCSharpCommentsPreservingLiterals(string content)
        => StripCommentsPreservingLiterals(content, TryConsumeCSharpLiteral);

    /// <summary>
    /// Removes <c>//</c> line comments and <c>/* ... */</c> block comments from JavaScript/
    /// TypeScript content, replacing their text with spaces (and preserved newlines). Single-,
    /// double- and backtick-delimited (template) string literals are skipped during the scan for
    /// comment starters and copied through unchanged, so a <c>/*</c> or <c>//</c> inside one does
    /// not falsely blank out the rest of the file or line. Known limitation: inside a template
    /// literal's <c>${ ... }</c> hole, only brace nesting is tracked, with the same limitation as
    /// <see cref="StripCSharpCommentsPreservingLiterals"/>.
    /// </summary>
    /// <param name="content">The raw file content.</param>
    /// <returns>The content with comments blanked out and literals preserved.</returns>
    /// <exception cref="InvalidOperationException">A <c>/*</c> block comment is never closed.</exception>
    private static string StripJavaScriptCommentsPreservingLiterals(string content)
        => StripCommentsPreservingLiterals(content, TryConsumeJavaScriptLiteral);

    private static string StripCommentsPreservingLiterals(string content, Func<string, int, int?> tryConsumeLiteral)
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

                if (i >= content.Length)
                {
                    throw new InvalidOperationException("Found an unterminated '/*' block comment.");
                }

                builder.Append("  ");
                i += 2;
                continue;
            }

            var literalEnd = tryConsumeLiteral(content, i);
            if (literalEnd is int end)
            {
                builder.Append(content, i, end - i);
                i = end;
                continue;
            }

            builder.Append(content[i]);
            i++;
        }

        return builder.ToString();
    }

    /// <summary>
    /// If a C# string, verbatim string, interpolated string, raw string or character literal
    /// starts at <paramref name="i"/>, returns the index just past its end; otherwise <see
    /// langword="null"/>.
    /// </summary>
    /// <param name="content">The file content being scanned.</param>
    /// <param name="i">The index to check for the start of a literal.</param>
    /// <returns>The index just past the literal's end, or <see langword="null"/> if none starts there.</returns>
    private static int? TryConsumeCSharpLiteral(string content, int i)
    {
        if (content[i] == '\'')
        {
            return ConsumeSimpleQuoted(content, i, '\'');
        }

        var quoteStart = i;
        while (quoteStart < content.Length && (content[quoteStart] == '@' || content[quoteStart] == '$'))
        {
            quoteStart++;
        }

        if (quoteStart >= content.Length || content[quoteStart] != '"')
        {
            return null;
        }

        var prefix = content[i..quoteStart];
        var isVerbatim = prefix.Contains('@');
        var isInterpolated = prefix.Contains('$');

        var quoteRunLength = 0;
        while (quoteStart + quoteRunLength < content.Length && content[quoteStart + quoteRunLength] == '"')
        {
            quoteRunLength++;
        }

        return quoteRunLength >= 3
            ? ConsumeRawString(content, quoteStart, quoteRunLength)
            : ConsumeCSharpQuotedString(content, quoteStart, isVerbatim, isInterpolated);
    }

    /// <summary>
    /// If a JavaScript/TypeScript single-, double- or backtick-delimited string literal starts at
    /// <paramref name="i"/>, returns the index just past its end; otherwise <see langword="null"/>.
    /// </summary>
    /// <param name="content">The file content being scanned.</param>
    /// <param name="i">The index to check for the start of a literal.</param>
    /// <returns>The index just past the literal's end, or <see langword="null"/> if none starts there.</returns>
    private static int? TryConsumeJavaScriptLiteral(string content, int i) => content[i] switch
    {
        '\'' => ConsumeSimpleQuoted(content, i, '\''),
        '"' => ConsumeSimpleQuoted(content, i, '"'),
        '`' => ConsumeTemplateLiteral(content, i),
        _ => null
    };

    private static int ConsumeSimpleQuoted(string content, int start, char quote)
    {
        var i = start + 1;
        while (i < content.Length)
        {
            if (content[i] == '\\' && i + 1 < content.Length)
            {
                i += 2;
                continue;
            }

            if (content[i] == quote)
            {
                return i + 1;
            }

            i++;
        }

        return content.Length;
    }

    private static int ConsumeCSharpQuotedString(string content, int quoteStart, bool isVerbatim, bool isInterpolated)
    {
        var i = quoteStart + 1;
        var interpolationDepth = 0;
        while (i < content.Length)
        {
            var c = content[i];
            if (interpolationDepth > 0)
            {
                if (c == '{')
                {
                    interpolationDepth++;
                }
                else if (c == '}')
                {
                    interpolationDepth--;
                }

                i++;
                continue;
            }

            if (!isVerbatim && c == '\\' && i + 1 < content.Length)
            {
                i += 2;
                continue;
            }

            if (c == '"')
            {
                if (isVerbatim && i + 1 < content.Length && content[i + 1] == '"')
                {
                    i += 2;
                    continue;
                }

                return i + 1;
            }

            if (isInterpolated && c == '{')
            {
                if (i + 1 < content.Length && content[i + 1] == '{')
                {
                    i += 2;
                    continue;
                }

                interpolationDepth = 1;
                i++;
                continue;
            }

            if (isInterpolated && c == '}' && i + 1 < content.Length && content[i + 1] == '}')
            {
                i += 2;
                continue;
            }

            i++;
        }

        return content.Length;
    }

    private static int ConsumeRawString(string content, int quoteStart, int quoteRunLength)
    {
        var i = quoteStart + quoteRunLength;
        while (i < content.Length)
        {
            if (content[i] == '"')
            {
                var runLength = 0;
                while (i + runLength < content.Length && content[i + runLength] == '"')
                {
                    runLength++;
                }

                if (runLength >= quoteRunLength)
                {
                    return i + runLength;
                }

                i += runLength;
                continue;
            }

            i++;
        }

        return content.Length;
    }

    private static int ConsumeTemplateLiteral(string content, int start)
    {
        var i = start + 1;
        var interpolationDepth = 0;
        while (i < content.Length)
        {
            var c = content[i];
            if (interpolationDepth > 0)
            {
                if (c == '{')
                {
                    interpolationDepth++;
                }
                else if (c == '}')
                {
                    interpolationDepth--;
                }

                i++;
                continue;
            }

            if (c == '\\' && i + 1 < content.Length)
            {
                i += 2;
                continue;
            }

            if (c == '`')
            {
                return i + 1;
            }

            if (c == '$' && i + 1 < content.Length && content[i + 1] == '{')
            {
                interpolationDepth = 1;
                i += 2;
                continue;
            }

            i++;
        }

        return content.Length;
    }
}
