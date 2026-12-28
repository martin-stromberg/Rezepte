using System.Text.RegularExpressions;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Deployment;

/// <summary>
/// Regression guard for issue #287: every Chromium start in the repository must go through the
/// central launch standard (<c>ChromiumLauncher</c> in .NET, <c>chromium-launcher.js</c> in
/// JavaScript), so no new call site can skip the switch that prevents Windows jumplist
/// artifacts. Known limits: starts through the Playwright CLI, <c>Process.Start</c> with a
/// browser path, reflection, or from PowerShell/shell/Python scripts are not detected by this
/// scanner; none of those exist in this repository today.
/// </summary>
public sealed class ChromiumLaunchGuardTests
{
    private const string VerifiedSwitch = "--test-type";
    private const string DotNetLauncherRelativePath = "Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs";
    private const string JavaScriptLauncherRelativePath = "scripts/screenshots/chromium-launcher.js";

    /// <summary>
    /// The guard infrastructure's own exact file paths. They legitimately reference the type
    /// names, member names and the ineffective switch as plain strings (scanner patterns, Theory
    /// test data, documentation), so they are excluded from the repository-wide scans by exact
    /// path, the same way the plan excludes "the guard files themselves".
    /// </summary>
    private static readonly string[] GuardInfrastructureRelativePaths =
        ["Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs", "Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs"];

    private static readonly string[] CSharpExtensions = [".cs"];
    private static readonly string[] JavaScriptExtensions = [".js", ".mjs", ".cjs", ".ts"];
    private static readonly string[] ExcludedDirectorySegments =
        [$"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
         $"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}", $"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}",
         $"{Path.DirectorySeparatorChar}wwwroot{Path.DirectorySeparatorChar}lib{Path.DirectorySeparatorChar}"];

    private static readonly Regex DotNetArgsArrayPattern = new(
        @"internal\s+static\s+readonly\s+IReadOnlyList<string>\s+Args\s*=\s*\[(?<items>[^\]]*)\]", RegexOptions.Compiled);
    private static readonly Regex JavaScriptArgsArrayPattern = new(
        @"ARGS\s*=\s*\[(?<items>[^\]]*)\]", RegexOptions.Compiled);
    private static readonly Regex StringLiteralPattern = new(@"[""'](?<value>[^""']*)[""']", RegexOptions.Compiled);
    private static readonly Regex DotNetArgsPassPattern = new(
        @"Args\s*=\s*Args\.ToList\(\)", RegexOptions.Compiled);
    private static readonly Regex JavaScriptArgsPassPattern = new(
        @"args\s*:\s*ARGS\b", RegexOptions.Compiled);

    /// <summary>
    /// No C#, JavaScript or TypeScript source file other than the two central launchers starts
    /// Chromium directly (R1–R3).
    /// </summary>
    [Fact]
    public void RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers()
    {
        var root = RepositoryPaths.FindRepositoryRoot().FullName;
        var csharpFiles = EnumerateSourceFiles(root, CSharpExtensions)
            .Where(file => !IsRepositoryPath(root, file, DotNetLauncherRelativePath))
            .ToList();
        var javaScriptFiles = EnumerateSourceFiles(root, JavaScriptExtensions)
            .Where(file => !IsRepositoryPath(root, file, JavaScriptLauncherRelativePath))
            .ToList();

        csharpFiles.Should().NotBeEmpty("the guard must actually scan C# sources");
        javaScriptFiles.Should().NotBeEmpty("the guard must actually scan JavaScript/TypeScript sources");

        var findings = csharpFiles
            .SelectMany(file => ChromiumLaunchScanner.FindCSharpViolations(File.ReadAllText(file))
                .Select(violation => Describe(root, file, violation)))
            .Concat(javaScriptFiles.SelectMany(file => ChromiumLaunchScanner.FindJavaScriptViolations(File.ReadAllText(file))
                .Select(violation => Describe(root, file, violation))))
            .ToList();

        findings.Should().BeEmpty();
    }

    /// <summary>
    /// Both central launchers contain the verified switch, use the same argument list, and pass
    /// it at every Chromium start they make (R4): the number of Chromium start calls must equal
    /// the number of places the central argument list is actually passed to one, in both stacks.
    /// The call count comes from <see cref="ChromiumLaunchScanner.CountLaunchCalls"/>, which stays
    /// accurate even across a line break or a local-variable receiver, unlike a literal
    /// <c>.Chromium.LaunchAsync</c>/<c>chromium.launch</c> text match (issue #287 review finding 3).
    /// </summary>
    [Fact]
    public void CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks()
    {
        var root = RepositoryPaths.FindRepositoryRoot().FullName;
        var dotNetContent = File.ReadAllText(Path.Combine(root, DotNetLauncherRelativePath.Replace('/', Path.DirectorySeparatorChar)));
        var jsLauncherPath = Path.Combine(root, JavaScriptLauncherRelativePath.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(jsLauncherPath).Should().BeTrue($"'{JavaScriptLauncherRelativePath}' must exist as the single JavaScript Chromium launcher");
        var jsContent = File.ReadAllText(jsLauncherPath);

        var dotNetArgs = ExtractStringArray(DotNetArgsArrayPattern, dotNetContent);
        var jsArgs = ExtractStringArray(JavaScriptArgsArrayPattern, jsContent);

        var dotNetLaunchCallCount = ChromiumLaunchScanner.CountLaunchCalls(dotNetContent, isJavaScript: false);
        var jsLaunchCallCount = ChromiumLaunchScanner.CountLaunchCalls(jsContent, isJavaScript: true);
        dotNetLaunchCallCount.Should().BeGreaterThan(0, "the .NET launcher must actually start Chromium");
        jsLaunchCallCount.Should().BeGreaterThan(0, "the JavaScript launcher must actually start Chromium");

        DotNetArgsPassPattern.Matches(dotNetContent).Count.Should().Be(dotNetLaunchCallCount,
            "every .NET Chromium start must pass the central argument list");
        JavaScriptArgsPassPattern.Matches(jsContent).Count.Should().Be(jsLaunchCallCount,
            "every JavaScript Chromium start must pass the central argument list");

        dotNetArgs.Should().Contain(VerifiedSwitch);
        jsArgs.Should().Contain(VerifiedSwitch);
        dotNetArgs.Should().Equal(jsArgs, "both stacks must use the exact same argument list");
    }

    /// <summary>
    /// <see cref="ChromiumLaunchScanner.CountLaunchCalls"/> counts a C# Chromium start call
    /// whether the receiver and the call are on one line, the dot is on the next line after the
    /// receiver, or the receiver is held in a local variable — the three shapes a third launch
    /// method added to <c>ChromiumLauncher.cs</c> could use without the previous, line-bound
    /// pattern noticing it had no argument list passed to it (issue #287 review finding 3).
    /// </summary>
    /// <param name="content">The C# source snippet to scan.</param>
    [Theory]
    [InlineData("return p.Chromium.LaunchAsync(options);")]
    [InlineData("return p.Chromium\n    .LaunchAsync(options);")]
    [InlineData("var t = p.Chromium; return t.LaunchAsync(options);")]
    public void CountLaunchCalls_DotNetReceiverShapes_AreAllCountedOnce(string content)
    {
        ChromiumLaunchScanner.CountLaunchCalls(content, isJavaScript: false).Should().Be(1);
    }

    /// <summary>
    /// The JavaScript counterpart of <see cref="CountLaunchCalls_DotNetReceiverShapes_AreAllCountedOnce"/>.
    /// </summary>
    /// <param name="content">The JavaScript source snippet to scan.</param>
    [Theory]
    [InlineData("return chromium.launch(options);")]
    [InlineData("return chromium\n  .launch(options);")]
    [InlineData("const c = chromium; return c.launch(options);")]
    public void CountLaunchCalls_JavaScriptReceiverShapes_AreAllCountedOnce(string content)
    {
        ChromiumLaunchScanner.CountLaunchCalls(content, isJavaScript: true).Should().Be(1);
    }

    /// <summary>
    /// A launch call mentioned only inside a comment is not counted, unlike the previous raw-text
    /// match used by <c>CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks</c>
    /// (issue #287 review finding 3).
    /// </summary>
    [Fact]
    public void CountLaunchCalls_MentionInComment_IsNotCounted()
    {
        ChromiumLaunchScanner.CountLaunchCalls("// p.Chromium.LaunchAsync(options);", isJavaScript: false).Should().Be(0);
    }

    /// <summary>
    /// The known-ineffective <c>--disable-custom-jumplist</c> switch is not used anywhere as an
    /// actual argument (R5); mentioning it in a comment (e.g. to document why it was rejected) is
    /// allowed.
    /// </summary>
    [Fact]
    public void RepositorySources_IneffectiveJumpListSwitch_IsNotUsed()
    {
        var root = RepositoryPaths.FindRepositoryRoot().FullName;
        var files = EnumerateSourceFiles(root, [.. CSharpExtensions, .. JavaScriptExtensions]).ToList();
        files.Should().NotBeEmpty();

        var findings = files
            .SelectMany(file => ChromiumLaunchScanner.FindIneffectiveSwitchUsages(File.ReadAllText(file), IsJavaScriptFile(file))
                .Select(violation => Describe(root, file, violation)))
            .ToList();

        findings.Should().BeEmpty();
    }

    /// <summary>
    /// The scanner reports every documented example of an unprotected C# launch, including ones a
    /// receiver-name allowlist would miss (an indexer, a null-conditional access, a call
    /// expression), and keeps reporting even when a preceding string literal contains <c>/*</c> or
    /// <c>//</c> (e.g. a glob pattern or a URL).
    /// </summary>
    /// <param name="content">The C# source snippet to scan.</param>
    [Theory]
    [InlineData("playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions());")]
    [InlineData("playwright.Chromium.LaunchPersistentContextAsync(dir, new BrowserTypeLaunchPersistentContextOptions());")]
    [InlineData("IBrowserType browserType = playwright.Chromium; browserType.LaunchAsync(new BrowserTypeLaunchOptions());")]
    [InlineData("IBrowserType browserType = playwright.Chromium; browserType.LaunchPersistentContextAsync(dir, new BrowserTypeLaunchPersistentContextOptions());")]
    [InlineData("var type = playwright.Chromium;")]
    [InlineData("browserType\n    .LaunchAsync(options);")]
    [InlineData("playwright[\"chromium\"].LaunchAsync(new());")]
    [InlineData("browserType?.LaunchAsync(new());")]
    [InlineData("browserType!.LaunchPersistentContextAsync(dir, new());")]
    [InlineData("GetBrowserType().LaunchAsync(new());")]
    [InlineData("var pattern = \"**/recipes/*\"; playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions());")]
    [InlineData("var url = \"https://example.invalid/path\"; playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions());")]
    public void FindViolations_UnprotectedLaunch_IsReported_CSharp(string content)
    {
        ChromiumLaunchScanner.FindCSharpViolations(content).Should().NotBeEmpty();
    }

    /// <summary>
    /// The indexer, null-conditional, null-forgiving and call-expression receivers are reported
    /// by the receiver check (R2) on their own, with no forbidden option type (R1) present to
    /// report instead; otherwise these examples would pass even if the receiver check itself were
    /// broken (issue #287 review finding 2).
    /// </summary>
    /// <param name="content">The C# source snippet to scan.</param>
    [Theory]
    [InlineData("playwright[\"chromium\"].LaunchAsync(new());")]
    [InlineData("browserType?.LaunchAsync(new());")]
    [InlineData("browserType!.LaunchPersistentContextAsync(dir, new());")]
    [InlineData("GetBrowserType().LaunchAsync(new());")]
    public void FindViolations_ReceiverOnlyExamples_AreReportedByReceiverRuleAlone(string content)
    {
        var violations = ChromiumLaunchScanner.FindCSharpViolations(content);

        violations.Should().ContainSingle()
            .Which.Description.Should().Contain("receiver other than");
    }

    /// <summary>
    /// The scanner reports every documented example of an unprotected JavaScript/TypeScript
    /// import, including package name variants, template-literal delimiters, a bare side-effect
    /// import and a line break between <c>from</c> and the package string.
    /// </summary>
    /// <param name="content">The JavaScript/TypeScript source snippet to scan.</param>
    [Theory]
    [InlineData("const { chromium } = require('playwright');")]
    [InlineData("import { chromium } from 'playwright';")]
    [InlineData("const { chromium } = await import('playwright');")]
    [InlineData("require('playwright-core');")]
    [InlineData("require('playwright-chromium');")]
    [InlineData("require('puppeteer-core');")]
    [InlineData("require('puppeteer');")]
    [InlineData("require('@playwright/test');")]
    [InlineData("require(`playwright`);")]
    [InlineData("import 'playwright';")]
    [InlineData("import { chromium } from\n  'playwright';")]
    public void FindViolations_UnprotectedLaunch_IsReported_JavaScript(string content)
    {
        ChromiumLaunchScanner.FindJavaScriptViolations(content).Should().NotBeEmpty();
    }

    /// <summary>
    /// The scanner does not flag calls through the central launcher, with a namespace prefix,
    /// across a line break, mentions inside comments, or unrelated code.
    /// </summary>
    /// <param name="content">The C# source snippet to scan.</param>
    [Theory]
    [InlineData("ChromiumLauncher.LaunchAsync(playwright);")]
    [InlineData("ChromiumLauncher.LaunchPersistentContextAsync(playwright, dir);")]
    [InlineData("Rezepte.Tests.Browser.Infrastructure.ChromiumLauncher.LaunchAsync(playwright);")]
    [InlineData("ChromiumLauncher\n    .LaunchAsync(playwright);")]
    [InlineData("// playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions());")]
    [InlineData("/* IBrowserType is only referenced here in a comment */")]
    [InlineData("var x = 1 + 2;")]
    public void FindViolations_CentralLauncherUsage_IsNotReported_CSharp(string content)
    {
        ChromiumLaunchScanner.FindCSharpViolations(content).Should().BeEmpty();
    }

    /// <summary>
    /// The scanner does not flag the JavaScript launcher's own relative import, mentions inside
    /// comments, or unrelated code.
    /// </summary>
    /// <param name="content">The JavaScript/TypeScript source snippet to scan.</param>
    [Theory]
    [InlineData("const { launchChromium } = require('./chromium-launcher');")]
    [InlineData("// const { chromium } = require('playwright');")]
    [InlineData("const x = 1;")]
    public void FindViolations_CentralLauncherUsage_IsNotReported_JavaScript(string content)
    {
        ChromiumLaunchScanner.FindJavaScriptViolations(content).Should().BeEmpty();
    }

    /// <summary>
    /// <see cref="ChromiumLaunchScanner.FindIneffectiveSwitchUsages"/> reports the switch as a
    /// string-literal argument in both languages, but not when it only appears inside a comment.
    /// </summary>
    /// <param name="content">The source snippet to scan.</param>
    /// <param name="isJavaScript">Whether the snippet is JavaScript instead of C#.</param>
    /// <param name="expectViolation">Whether a violation is expected.</param>
    [Theory]
    [InlineData("internal static readonly IReadOnlyList<string> Args = [\"--disable-custom-jumplist\"];", false, true)]
    [InlineData("// Rejected: --disable-custom-jumplist has no effect on the builds in use.", false, false)]
    [InlineData("const ARGS = ['--disable-custom-jumplist'];", true, true)]
    [InlineData("// Rejected: --disable-custom-jumplist has no effect on the builds in use.", true, false)]
    public void FindIneffectiveSwitchUsages_ReportsLiteralsButNotComments(string content, bool isJavaScript, bool expectViolation)
    {
        var violations = ChromiumLaunchScanner.FindIneffectiveSwitchUsages(content, isJavaScript);

        if (expectViolation)
        {
            violations.Should().NotBeEmpty();
        }
        else
        {
            violations.Should().BeEmpty();
        }
    }

    /// <summary>
    /// An unterminated <c>/*</c> block comment is reported as an error rather than silently
    /// blanking out the rest of the file.
    /// </summary>
    [Fact]
    public void FindCSharpViolations_UnterminatedBlockComment_Throws()
    {
        var act = () => ChromiumLaunchScanner.FindCSharpViolations("playwright.Chromium.LaunchAsync(x); /* never closed");

        act.Should().Throw<InvalidOperationException>();
    }

    private static string Describe(string root, string file, ChromiumLaunchViolation violation)
        => $"{Path.GetRelativePath(root, file)}:{violation.LineNumber}: {violation.Description}";

    private static IReadOnlyList<string> ExtractStringArray(Regex arrayPattern, string content)
    {
        var match = arrayPattern.Match(content);
        match.Success.Should().BeTrue("the launcher must declare its argument list in the expected form");
        return StringLiteralPattern.Matches(match.Groups["items"].Value)
            .Select(literal => literal.Groups["value"].Value)
            .ToList();
    }

    private static bool IsRepositoryPath(string root, string absolutePath, string relativePath)
        => string.Equals(absolutePath, Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar)), StringComparison.OrdinalIgnoreCase);

    private static bool IsJavaScriptFile(string file)
        => JavaScriptExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> EnumerateSourceFiles(string root, string[] extensions)
    {
        var guardFiles = GuardInfrastructureRelativePaths
            .Select(path => Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var extension in extensions)
        {
            foreach (var file in Directory.EnumerateFiles(root, $"*{extension}", SearchOption.AllDirectories))
            {
                if (!ExcludedDirectorySegments.Any(segment => file.Contains(segment, StringComparison.OrdinalIgnoreCase))
                    && !guardFiles.Contains(file))
                {
                    yield return file;
                }
            }
        }
    }
}
