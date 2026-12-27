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
    /// Both central launchers contain the verified switch and use the same argument list (R4).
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

        Regex.Matches(dotNetContent, @"Args\s*=\s*Args\.ToList\(\)").Count.Should().Be(2,
            "both LaunchAsync and LaunchPersistentContextAsync must pass the central argument list");

        dotNetArgs.Should().Contain(VerifiedSwitch);
        jsArgs.Should().Contain(VerifiedSwitch);
        dotNetArgs.Should().Equal(jsArgs, "both stacks must use the exact same argument list");
    }

    /// <summary>
    /// The known-ineffective <c>--disable-custom-jumplist</c> switch is not used anywhere (R5).
    /// </summary>
    [Fact]
    public void RepositorySources_IneffectiveJumpListSwitch_IsNotUsed()
    {
        var root = RepositoryPaths.FindRepositoryRoot().FullName;
        var files = EnumerateSourceFiles(root, [.. CSharpExtensions, .. JavaScriptExtensions]).ToList();
        files.Should().NotBeEmpty();

        var findings = files
            .SelectMany(file => ChromiumLaunchScanner.FindIneffectiveSwitchUsages(File.ReadAllText(file))
                .Select(violation => Describe(root, file, violation)))
            .ToList();

        findings.Should().BeEmpty();
    }

    /// <summary>
    /// The scanner reports every documented example of an unprotected launch.
    /// </summary>
    /// <param name="content">The source snippet to scan.</param>
    /// <param name="isJavaScript">Whether the snippet is JavaScript instead of C#.</param>
    [Theory]
    [InlineData("playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions());", false)]
    [InlineData("playwright.Chromium.LaunchPersistentContextAsync(dir, new BrowserTypeLaunchPersistentContextOptions());", false)]
    [InlineData("IBrowserType browserType = playwright.Chromium; browserType.LaunchAsync(new BrowserTypeLaunchOptions());", false)]
    [InlineData("IBrowserType browserType = playwright.Chromium; browserType.LaunchPersistentContextAsync(dir, new BrowserTypeLaunchPersistentContextOptions());", false)]
    [InlineData("var type = playwright.Chromium;", false)]
    [InlineData("browserType\n    .LaunchAsync(options);", false)]
    [InlineData("const { chromium } = require('playwright');", true)]
    [InlineData("import { chromium } from 'playwright';", true)]
    [InlineData("const { chromium } = await import('playwright');", true)]
    public void FindViolations_UnprotectedLaunch_IsReported(string content, bool isJavaScript)
    {
        var violations = isJavaScript
            ? ChromiumLaunchScanner.FindJavaScriptViolations(content)
            : ChromiumLaunchScanner.FindCSharpViolations(content);

        violations.Should().NotBeEmpty();
    }

    /// <summary>
    /// The scanner does not flag calls through the central launcher, with a namespace prefix,
    /// across a line break, or mentions inside comments.
    /// </summary>
    /// <param name="content">The source snippet to scan.</param>
    [Theory]
    [InlineData("ChromiumLauncher.LaunchAsync(playwright);")]
    [InlineData("ChromiumLauncher.LaunchPersistentContextAsync(playwright, dir);")]
    [InlineData("Rezepte.Tests.Browser.Infrastructure.ChromiumLauncher.LaunchAsync(playwright);")]
    [InlineData("ChromiumLauncher\n    .LaunchAsync(playwright);")]
    [InlineData("// playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions());")]
    [InlineData("/* IBrowserType is only referenced here in a comment */")]
    public void FindViolations_CentralLauncherUsage_IsNotReported(string content)
    {
        ChromiumLaunchScanner.FindCSharpViolations(content).Should().BeEmpty();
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
