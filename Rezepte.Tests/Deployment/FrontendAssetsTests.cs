using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Deployment;

/// <summary>
/// Verifies that frontend assets are served locally from wwwroot/lib instead of external CDNs.
/// </summary>
public class FrontendAssetsTests
{
    private static readonly Regex[] ExternalResourcePatterns =
    [
        new(@"<script[^>]*\ssrc\s*=\s*[""']?(https?:)?//", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"<link[^>]*\shref\s*=\s*[""']?(https?:)?//", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"\bimport\s*\(\s*[""'`](https?:)?//", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"\bimport\s+[^;]*?from\s*[""'](https?:)?//", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"@import\s+(url\()?\s*[""']?(https?:)?//", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"url\(\s*[""']?(https?:)?//", RegexOptions.IgnoreCase | RegexOptions.Compiled)
    ];

    private static readonly Regex LibAssetReferencePattern = new(@"@Assets\[""(lib/[^""]+)""\]", RegexOptions.Compiled);

    /// <summary>
    /// Runtime markup, scripts and styles of the web app do not load scripts, styles or fonts from external hosts.
    /// </summary>
    [Fact]
    public void RuntimeFiles_ShouldNotReferenceExternalScriptsStylesOrFonts()
    {
        var webRoot = Path.Combine(RepositoryPaths.FindRepositoryRoot().FullName, "Rezepte.Web");
        var files = Directory.EnumerateFiles(Path.Combine(webRoot, "Components"), "*.razor", SearchOption.AllDirectories)
            .Concat(new[] { "*.js", "*.css", "*.html" }
                .SelectMany(pattern => Directory.EnumerateFiles(Path.Combine(webRoot, "wwwroot"), pattern, SearchOption.AllDirectories)))
            .ToArray();

        files.Should().Contain(path => path.EndsWith("App.razor", StringComparison.Ordinal));

        var findings = files
            .SelectMany(path => ExternalResourcePatterns
                .SelectMany(pattern => pattern.Matches(File.ReadAllText(path)))
                .Select(match => $"{Path.GetRelativePath(webRoot, path)}: {match.Value}"))
            .ToArray();

        findings.Should().BeEmpty();
    }

    /// <summary>
    /// Every vendored file matches the SHA-256 hash pinned in scripts/frontend-assets.json and no unlisted files exist.
    /// </summary>
    [Fact]
    public void VendoredAssets_ShouldMatchPinnedManifest()
    {
        var root = RepositoryPaths.FindRepositoryRoot().FullName;
        using var manifest = JsonDocument.Parse(RepositoryPaths.ReadRepositoryFile("scripts", "frontend-assets.json"));
        var targetRoot = Path.Combine(root, manifest.RootElement.GetProperty("targetDirectory").GetString()!);

        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var package in manifest.RootElement.GetProperty("packages").EnumerateArray())
        {
            var name = package.GetProperty("name").GetString()!;
            package.GetProperty("integrity").GetString().Should().StartWith("sha512-");
            var files = package.GetProperty("files").EnumerateArray()
                .Select(file => (Path: file.GetProperty("path").GetString()!, Sha256: file.GetProperty("sha256").GetString()!))
                .ToArray();
            files.Select(file => file.Path).Should().Contain("LICENSE", $"{name} must ship its license");

            foreach (var file in files)
                expected[$"{name}/{file.Path}"] = file.Sha256;
        }

        var actual = Directory.EnumerateFiles(targetRoot, "*", SearchOption.AllDirectories)
            .ToDictionary(
                path => Path.GetRelativePath(targetRoot, path).Replace('\\', '/'),
                path => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),
                StringComparer.Ordinal);

        actual.Should().BeEquivalentTo(expected);
    }

    /// <summary>
    /// All local library assets referenced by App.razor exist and every vendored package is listed in the third-party notices.
    /// </summary>
    [Fact]
    public void AppReferences_ShouldResolveToVendoredFilesListedInNotices()
    {
        var root = RepositoryPaths.FindRepositoryRoot().FullName;
        var markup = RepositoryPaths.ReadRepositoryFile("Rezepte.Web", "Components", "App.razor");
        var references = LibAssetReferencePattern.Matches(markup).Select(match => match.Groups[1].Value).ToArray();

        references.Should().Contain(
        [
            "lib/bootstrap/dist/css/bootstrap.min.css",
            "lib/bootstrap/dist/js/bootstrap.bundle.min.js",
            "lib/bootstrap-icons/font/bootstrap-icons.min.css",
            "lib/cropperjs/dist/cropper.min.css",
            "lib/cropperjs/dist/cropper.min.js"
        ]);
        references.Should().OnlyContain(reference => File.Exists(Path.Combine(root, "Rezepte.Web", "wwwroot", reference)));

        var notices = RepositoryPaths.ReadRepositoryFile("THIRD-PARTY-NOTICES.md");
        using var manifest = JsonDocument.Parse(RepositoryPaths.ReadRepositoryFile("scripts", "frontend-assets.json"));
        foreach (var package in manifest.RootElement.GetProperty("packages").EnumerateArray())
        {
            notices.Should().Contain($"https://www.npmjs.com/package/{package.GetProperty("name").GetString()}");
            notices.Should().Contain($"| {package.GetProperty("version").GetString()} |");
        }
    }

    /// <summary>
    /// The icon stylesheet resolves its font files relative to its own location inside wwwroot/lib.
    /// </summary>
    [Fact]
    public void BootstrapIconsStylesheet_ShouldReferenceVendoredFonts()
    {
        var root = RepositoryPaths.FindRepositoryRoot().FullName;
        var fontDirectory = Path.Combine(root, "Rezepte.Web", "wwwroot", "lib", "bootstrap-icons", "font");
        var css = File.ReadAllText(Path.Combine(fontDirectory, "bootstrap-icons.min.css"));

        var fontUrls = Regex.Matches(css, @"url\(""([^""?]+)").Select(match => match.Groups[1].Value).ToArray();

        fontUrls.Should().NotBeEmpty();
        fontUrls.Should().OnlyContain(url => File.Exists(Path.Combine(fontDirectory, url)));
    }
}
