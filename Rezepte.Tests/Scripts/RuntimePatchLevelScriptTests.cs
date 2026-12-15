using System.Diagnostics;
using System.Text.Json;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Scripts;

/// <summary>
/// Tests for scripts/Test-RuntimePatchLevel.ps1, the runtime patch level gate of the release pipeline.
/// </summary>
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public sealed class RuntimePatchLevelScriptTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "rezepte-runtime-patch-tests", Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Creates the temporary working directory.
    /// </summary>
    public RuntimePatchLevelScriptTests()
    {
        Directory.CreateDirectory(_root);
    }

    /// <summary>
    /// Deletes the temporary working directory.
    /// </summary>
    public void Dispose() => TempDirectoryCleanup.DeleteBestEffort(_root);

    /// <summary>
    /// Artifacts bundling the newest runtime pass and print expected and actual versions.
    /// </summary>
    [Fact]
    public void CurrentRuntimePasses()
    {
        var linux = CreatePublish("linux", "11.0.1", "11.0.1");
        var windows = CreatePublish("win", "11.0.1", "11.0.1");

        var result = Run("Enforce", WriteReleases(), linux, windows);

        result.ExitCode.Should().Be(0, result.Output + result.Error);
        result.Output.Should().Contain("Microsoft.NETCore.App bundled 11.0.1, newest security 11.0.1, newest 11.0.1");
        result.Output.Should().Contain("Microsoft.AspNetCore.App bundled 11.0.1, newest security 11.0.1, newest 11.0.1");
        result.Output.Should().NotContain("::error::").And.NotContain("::warning::");
    }

    /// <summary>
    /// A runtime older than the newest security release fails in Enforce mode.
    /// </summary>
    [Fact]
    public void OutdatedSecurityRuntimeFailsInEnforceMode()
    {
        var linux = CreatePublish("linux", "11.0.1", "11.0.1");
        var windows = CreatePublish("win", "11.0.1", "11.0.0");

        var result = Run("Enforce", WriteReleases(), linux, windows);

        result.ExitCode.Should().Be(1);
        result.Output.Should().Contain("::error::").And.Contain("Microsoft.AspNetCore.App 11.0.0 is older than security release 11.0.1");
    }

    /// <summary>
    /// A runtime older than the newest security release is only reported in Warn mode.
    /// </summary>
    [Fact]
    public void OutdatedSecurityRuntimeWarnsInWarnMode()
    {
        var linux = CreatePublish("linux", "11.0.0", "11.0.0");

        var result = Run("Warn", WriteReleases(), linux);

        result.ExitCode.Should().Be(0, result.Output + result.Error);
        result.Output.Should().Contain("::warning::").And.NotContain("::error::");
    }

    /// <summary>
    /// Versions are compared semantically, not as strings.
    /// </summary>
    [Fact]
    public void VersionsAreComparedSemantically()
    {
        var linux = CreatePublish("linux", "11.0.10", "11.0.10");
        var releases = WriteReleases(("11.0.9", true), ("11.0.10", true));

        var result = Run("Enforce", releases, linux);

        result.ExitCode.Should().Be(0, result.Output + result.Error);
        result.Output.Should().Contain("newest security 11.0.10, newest 11.0.10");
    }

    /// <summary>
    /// A newer non-security release only produces a warning, even in Enforce mode.
    /// </summary>
    [Fact]
    public void NewerNonSecurityReleaseOnlyWarns()
    {
        var linux = CreatePublish("linux", "11.0.1", "11.0.1");
        var releases = WriteReleases(("11.0.1", true), ("11.0.2", false));

        var result = Run("Enforce", releases, linux);

        result.ExitCode.Should().Be(0, result.Output + result.Error);
        result.Output.Should().Contain("::warning::").And.Contain("not a security release");
    }

    /// <summary>
    /// Pre-release runtimes are older than the corresponding stable security release.
    /// </summary>
    [Fact]
    public void PrereleaseRuntimeFailsAgainstStableSecurityRelease()
    {
        var linux = CreatePublish("linux", "11.0.0-rc.3.26522.148", "11.0.0-rc.3.26522.148");

        var result = Run("Enforce", WriteReleases(), linux);

        result.ExitCode.Should().Be(1);
        result.Output.Should().Contain("Microsoft.NETCore.App 11.0.0-rc.3.26522.148 is older than security release 11.0.1");
    }

    /// <summary>
    /// A missing shared framework entry fails the check.
    /// </summary>
    [Fact]
    public void MissingFrameworkFails()
    {
        var linux = CreatePublish("linux", "11.0.1", aspNetCoreVersion: null);

        var result = Run("Enforce", WriteReleases(), linux);

        result.ExitCode.Should().Be(1);
        result.Output.Should().Contain("Microsoft.AspNetCore.App is not bundled");
    }

    /// <summary>
    /// A framework-dependent output without includedFrameworks fails the check.
    /// </summary>
    [Fact]
    public void FrameworkDependentOutputFails()
    {
        var directory = Path.Combine(_root, "framework-dependent");
        Directory.CreateDirectory(directory);
        File.WriteAllText(
            Path.Combine(directory, "Rezepte.Web.runtimeconfig.json"),
            """{"runtimeOptions":{"tfm":"net11.0","frameworks":[{"name":"Microsoft.NETCore.App","version":"11.0.0"}]}}""");

        var result = Run("Enforce", WriteReleases(), directory);

        result.ExitCode.Should().Be(1);
        result.Output.Should().Contain("no runtimeOptions.includedFrameworks");
    }

    /// <summary>
    /// Unavailable release metadata fails closed in Enforce mode and only warns in Warn mode.
    /// </summary>
    [Theory]
    [InlineData("Enforce", 1, "::error::")]
    [InlineData("Warn", 0, "::warning::")]
    public void UnavailableMetadataFollowsMode(string mode, int expectedExitCode, string expectedAnnotation)
    {
        var linux = CreatePublish("linux", "11.0.1", "11.0.1");

        var result = Run(mode, Path.Combine(_root, "missing-releases.json"), linux);

        result.ExitCode.Should().Be(expectedExitCode, result.Output + result.Error);
        result.Output.Should().Contain(expectedAnnotation).And.Contain("Could not load .NET 11.0 release metadata");
    }

    private string CreatePublish(string name, string netCoreVersion, string? aspNetCoreVersion)
    {
        var directory = Path.Combine(_root, name);
        Directory.CreateDirectory(directory);

        var frameworks = new List<object> { new { name = "Microsoft.NETCore.App", version = netCoreVersion } };
        if (aspNetCoreVersion is not null)
            frameworks.Add(new { name = "Microsoft.AspNetCore.App", version = aspNetCoreVersion });

        var runtimeConfig = new { runtimeOptions = new { tfm = "net11.0", includedFrameworks = frameworks } };
        File.WriteAllText(Path.Combine(directory, "Rezepte.Web.runtimeconfig.json"), JsonSerializer.Serialize(runtimeConfig));
        return directory;
    }

    private string WriteReleases(params (string Version, bool Security)[] releases)
    {
        if (releases.Length == 0)
            releases = [("11.0.0", true), ("11.0.1", true)];

        var metadata = new Dictionary<string, object>
        {
            ["channel-version"] = "11.0",
            ["releases"] = releases.Select(release => new Dictionary<string, object>
            {
                ["release-version"] = release.Version,
                ["security"] = release.Security,
                ["runtime"] = new { version = release.Version },
                ["aspnetcore-runtime"] = new { version = release.Version }
            }).ToArray()
        };

        var path = Path.Combine(_root, $"releases-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(metadata));
        return path;
    }

    private static ScriptResult Run(string mode, string releasesJsonPath, params string[] publishDirectories)
    {
        var startInfo = new ProcessStartInfo(PowerShellPath)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        startInfo.Environment.Remove("GITHUB_STEP_SUMMARY");

        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", ScriptPath, "-Mode", mode, "-ReleasesJsonPath", releasesJsonPath, "-PublishDirectory", string.Join(',', publishDirectories) })
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo)!;
        var errorTask = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return new ScriptResult(process.ExitCode, output, errorTask.Result);
    }

    private static string ScriptPath
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Rezepte.sln")))
                directory = directory.Parent;

            return directory is null
                ? throw new DirectoryNotFoundException("Repository root could not be located.")
                : Path.Combine(directory.FullName, "scripts", "Test-RuntimePatchLevel.ps1");
        }
    }

    private static string PowerShellPath =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(directory => new[] { "pwsh", "pwsh.exe" }.Select(name => Path.Combine(directory, name)))
            .FirstOrDefault(File.Exists) ?? "pwsh";

    private sealed record ScriptResult(int ExitCode, string Output, string Error);
}
