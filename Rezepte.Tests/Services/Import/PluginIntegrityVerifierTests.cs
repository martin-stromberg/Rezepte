using FluentAssertions;
using Microsoft.Extensions.Logging;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Services.Import.Plugins;
using Xunit;

namespace Rezepte.Tests.Services.Import;

/// <summary>
/// Tests for <see cref="PluginIntegrityVerifier"/> covering manifest verification, flat-DLL
/// sidecars, administrator approvals and the optional Unix permission warning.
/// </summary>
public sealed class PluginIntegrityVerifierTests : PluginDirectoryRegistryTestsBase
{
    /// <summary>
    /// Verify directory should succeed with matching manifest.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldSucceed_WithMatchingManifest()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.WriteManifest(pluginDir);

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.Verified);
        result.Error.Should().BeNull();
    }

    /// <summary>
    /// Verify directory should fail when file hash differs.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldFail_WhenFileHashDiffers()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.WriteManifest(pluginDir);
        File.WriteAllText(Path.Combine(pluginDir, "Foo.dll"), "tampered");

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.HashMismatch);
    }

    /// <summary>
    /// Verify directory should fail when manifest missing.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldFail_WhenManifestMissing()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.MissingManifest);
        result.ComputedManifestSha256.Should().MatchRegex("^[0-9a-f]{64}$");
        result.ArtifactPath.Should().Be(pluginDir);
    }

    /// <summary>
    /// Verify directory should fail when unlisted dll present.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldFail_WhenUnlistedDllPresent()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.WriteManifest(pluginDir);
        File.WriteAllText(Path.Combine(pluginDir, "Extra.dll"), "unexpected");

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.UnexpectedFiles);
    }

    /// <summary>
    /// Verify directory should fail when an unlisted non-dll file is present.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldFail_WhenUnlistedNonDllFilePresent()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.WriteManifest(pluginDir);
        File.WriteAllText(Path.Combine(pluginDir, "notes.txt"), "added after verification");

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.UnexpectedFiles,
            "directory manifests require full coverage, not only .dll files");
        result.ArtifactPath.Should().Be(pluginDir);
    }

    /// <summary>
    /// Verify directory should fail when an unlisted resolver steering file is present.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldFail_WhenUnlistedDepsJsonPresent()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.WriteManifest(pluginDir);
        File.WriteAllText(Path.Combine(pluginDir, "Foo.deps.json"), "{}");

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.UnexpectedFiles,
            "a deps.json added after verification could redirect dependency resolution");
    }

    /// <summary>
    /// Verify file should fail when an unlisted resolver steering file is present next to a
    /// sidecar-covered flat dll.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenUnlistedResolverFilePresent()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        var hash = sut.ComputeFileSha256(dllPath);
        File.WriteAllText(
            dllPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n    { \"path\": \"Foo.dll\", \"sha256\": \"" + hash + "\" }\n  ]\n}\n");
        File.WriteAllText(Path.Combine(workspace.PluginRoot, "Foo.deps.json"), "{}");

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.UnexpectedFiles,
            "an existing deps.json steering file must be listed in the sidecar");
        result.ArtifactPath.Should().Be(dllPath);
    }

    /// <summary>
    /// Verify file should succeed when the resolver steering files are listed in the sidecar.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WhenResolverFilesListedInSidecar()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        File.WriteAllText(Path.Combine(workspace.PluginRoot, "Foo.deps.json"), "{}");
        File.WriteAllText(Path.Combine(workspace.PluginRoot, "Foo.runtimeconfig.json"), "{}");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        var files = new[] { "Foo.dll", "Foo.deps.json", "Foo.runtimeconfig.json" }
            .OrderBy(p => p, StringComparer.Ordinal)
            .Select(p => $"    {{ \"path\": \"{p}\", \"sha256\": \"{sut.ComputeFileSha256(Path.Combine(workspace.PluginRoot, p))}\" }}");
        File.WriteAllText(
            dllPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n" + string.Join(",\n", files) + "\n  ]\n}\n");

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.Verified);
    }

    /// <summary>
    /// Verify file should fail when a resolver steering file changed after the flat dll was
    /// approved, because the approval hash covers the steering files too.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenSteeringFileChangedAfterApproval()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var depsPath = Path.Combine(workspace.PluginRoot, "Foo.deps.json");
        File.WriteAllText(dllPath, "assembly");
        File.WriteAllText(depsPath, "{}");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.ApproveArtifact(dllPath, "admin");
        File.WriteAllText(depsPath, "{\"redirect\":true}");

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.MissingManifest,
            "the approval fingerprint covers the resolver steering files");
    }

    /// <summary>
    /// Verify file should report the dll as artifact path when the sidecar hash mismatches.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldReportDllArtifactPath_WhenSidecarHashMismatch()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        File.WriteAllText(
            dllPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n    { \"path\": \"Foo.dll\", \"sha256\": \"" + new string('0', 64) + "\" }\n  ]\n}\n");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.HashMismatch);
        result.ArtifactPath.Should().Be(dllPath, "the artifact of a flat dll failure is the dll, not the plugin root");
    }

    /// <summary>
    /// Verify file should succeed when the flat dll is listed — with a matching hash — in
    /// the sidecar of a sibling flat artifact.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WhenCoveredBySiblingSidecar()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var barPath = Path.Combine(workspace.PluginRoot, "Bar.dll");
        File.WriteAllText(fooPath, "assembly foo");
        File.WriteAllText(barPath, "assembly bar");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        File.WriteAllText(
            fooPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }},\n"
            + $"    {{ \"path\": \"Bar.dll\", \"sha256\": \"{sut.ComputeFileSha256(barPath)}\" }}\n"
            + "  ]\n}\n");

        var result = sut.VerifyFile(barPath);

        result.Kind.Should().Be(PluginIntegrityKind.Verified,
            "a flat dll listed in a sibling sidecar is verified through that manifest");
        result.ArtifactPath.Should().Be(barPath);
    }

    /// <summary>
    /// Verify file should fail when the sibling sidecar entry does not match the flat dll
    /// content — the file is then not bound by any manifest.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenSiblingSidecarEntryHashDiffers()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var barPath = Path.Combine(workspace.PluginRoot, "Bar.dll");
        File.WriteAllText(fooPath, "assembly foo");
        File.WriteAllText(barPath, "assembly bar");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        File.WriteAllText(
            fooPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }},\n"
            + $"    {{ \"path\": \"Bar.dll\", \"sha256\": \"{new string('0', 64)}\" }}\n"
            + "  ]\n}\n");

        var result = sut.VerifyFile(barPath);

        result.Kind.Should().Be(PluginIntegrityKind.MissingManifest,
            "a mismatching sidecar entry does not bind the file's bytes");
    }

    /// <summary>
    /// Verify file should keep searching sibling sidecars until a name-matching entry with a
    /// matching hash is found, so coverage does not depend on the enumeration order.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WhenAnotherSiblingSidecarEntryMatches()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(fooPath, "assembly foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        // Two sibling sidecars list Foo.dll — the one that enumerates first carries a
        // non-matching hash, the second one binds the actual bytes.
        File.WriteAllText(
            Path.Combine(workspace.PluginRoot, "AAA.dll" + PluginIntegrityVerifier.SidecarSuffix),
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{new string('0', 64)}\" }}\n"
            + "  ]\n}\n");
        File.WriteAllText(
            Path.Combine(workspace.PluginRoot, "ZZZ.dll" + PluginIntegrityVerifier.SidecarSuffix),
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }}\n"
            + "  ]\n}\n");

        var result = sut.VerifyFile(fooPath);

        result.Kind.Should().Be(PluginIntegrityKind.Verified,
            "coverage must be decided by a hash-matching entry, not by the first name hit");
    }

    /// <summary>
    /// Verify file should fail when a sibling-sidecar-covered flat dll has a resolver steering
    /// file that no sibling manifest binds.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenSiblingCoveredDllHasUnlistedSteeringFile()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var barPath = Path.Combine(workspace.PluginRoot, "Bar.dll");
        File.WriteAllText(fooPath, "assembly foo");
        File.WriteAllText(barPath, "assembly bar");
        File.WriteAllText(Path.Combine(workspace.PluginRoot, "Foo.deps.json"), "{}");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        File.WriteAllText(
            barPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Bar.dll\", \"sha256\": \"{sut.ComputeFileSha256(barPath)}\" }},\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }}\n"
            + "  ]\n}\n");

        var result = sut.VerifyFile(fooPath);

        result.Kind.Should().Be(PluginIntegrityKind.UnexpectedFiles,
            "a deps.json no sibling manifest binds could steer resolution unverified");
        result.ArtifactPath.Should().Be(fooPath);
    }

    /// <summary>
    /// Verify file should succeed when the sibling-covered flat dll and its resolver steering
    /// files are all listed with matching hashes in sibling manifests.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WhenSiblingCoveredDllSteeringFilesListed()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var barPath = Path.Combine(workspace.PluginRoot, "Bar.dll");
        var depsPath = Path.Combine(workspace.PluginRoot, "Foo.deps.json");
        var runtimeConfigPath = Path.Combine(workspace.PluginRoot, "Foo.runtimeconfig.json");
        File.WriteAllText(fooPath, "assembly foo");
        File.WriteAllText(barPath, "assembly bar");
        File.WriteAllText(depsPath, "{}");
        File.WriteAllText(runtimeConfigPath, "{}");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        File.WriteAllText(
            barPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Bar.dll\", \"sha256\": \"{sut.ComputeFileSha256(barPath)}\" }},\n"
            + $"    {{ \"path\": \"Foo.deps.json\", \"sha256\": \"{sut.ComputeFileSha256(depsPath)}\" }},\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }},\n"
            + $"    {{ \"path\": \"Foo.runtimeconfig.json\", \"sha256\": \"{sut.ComputeFileSha256(runtimeConfigPath)}\" }}\n"
            + "  ]\n}\n");

        var result = sut.VerifyFile(fooPath);

        result.Kind.Should().Be(PluginIntegrityKind.Verified,
            "the dll and its steering files are bound by the sibling manifest");
    }

    /// <summary>
    /// Verify file should fail when a sibling manifest lists the steering file of a covered
    /// flat dll with a non-matching hash and no other manifest binds it.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenSiblingCoveredDllSteeringFileHashDiffers()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var barPath = Path.Combine(workspace.PluginRoot, "Bar.dll");
        File.WriteAllText(fooPath, "assembly foo");
        File.WriteAllText(barPath, "assembly bar");
        File.WriteAllText(Path.Combine(workspace.PluginRoot, "Foo.deps.json"), "{}");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        File.WriteAllText(
            barPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Bar.dll\", \"sha256\": \"{sut.ComputeFileSha256(barPath)}\" }},\n"
            + $"    {{ \"path\": \"Foo.deps.json\", \"sha256\": \"{new string('0', 64)}\" }},\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }}\n"
            + "  ]\n}\n");

        var result = sut.VerifyFile(fooPath);

        result.Kind.Should().Be(PluginIntegrityKind.UnexpectedFiles,
            "a steering file listed with a stale hash is not bound by the manifest");
    }

    /// <summary>
    /// Verify file should report the flat dll as approved when a matching administrator
    /// approval exists, even though a sibling sidecar covers the dll but not its resolver
    /// steering file — the approval fingerprint binds the steering files too, so the
    /// artifact must not be rejected past an explicit release.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WhenApprovedDespiteUnlistedSiblingSteeringFile()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var barPath = Path.Combine(workspace.PluginRoot, "Bar.dll");
        File.WriteAllText(fooPath, "assembly foo");
        File.WriteAllText(barPath, "assembly bar");
        File.WriteAllText(Path.Combine(workspace.PluginRoot, "Foo.deps.json"), "{}");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        File.WriteAllText(
            barPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Bar.dll\", \"sha256\": \"{sut.ComputeFileSha256(barPath)}\" }},\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }}\n"
            + "  ]\n}\n");
        sut.ApproveArtifact(fooPath, "admin");

        var result = sut.VerifyFile(fooPath);

        result.Kind.Should().Be(PluginIntegrityKind.Approved,
            "the approval fingerprint covers the dll and its resolver steering files");
        result.ArtifactPath.Should().Be(fooPath);
    }

    /// <summary>
    /// Verify file should keep reporting unexpected files when the administrator approval
    /// no longer matches the artifact fingerprint — a stale approval does not downgrade
    /// the sibling-coverage failure to a missing manifest.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenApprovalStaleAndSiblingSteeringFileUnlisted()
    {
        using var workspace = new TempWorkspace();
        var fooPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        var barPath = Path.Combine(workspace.PluginRoot, "Bar.dll");
        var depsPath = Path.Combine(workspace.PluginRoot, "Foo.deps.json");
        File.WriteAllText(fooPath, "assembly foo");
        File.WriteAllText(barPath, "assembly bar");
        File.WriteAllText(depsPath, "{}");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        File.WriteAllText(
            barPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n"
            + $"    {{ \"path\": \"Bar.dll\", \"sha256\": \"{sut.ComputeFileSha256(barPath)}\" }},\n"
            + $"    {{ \"path\": \"Foo.dll\", \"sha256\": \"{sut.ComputeFileSha256(fooPath)}\" }}\n"
            + "  ]\n}\n");
        sut.ApproveArtifact(fooPath, "admin");
        File.WriteAllText(depsPath, "{\"redirect\":true}");

        var result = sut.VerifyFile(fooPath);

        result.Kind.Should().Be(PluginIntegrityKind.UnexpectedFiles,
            "the steering file changed after the approval, so its hash no longer matches");
        result.ArtifactPath.Should().Be(fooPath);
    }

    /// <summary>
    /// Verify file should ignore an approval entry whose persisted root cannot be resolved
    /// to a path instead of propagating a path exception.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenApprovalEntryRootMalformed()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        var manifestSha256 = sut.ComputeArtifactManifestHash(dllPath);
        var registry = CreateRegistry(workspace);
        var state = registry.LoadState();
        state.IntegrityApprovals =
        [
            new PluginIntegrityApprovalEntry
            {
                Root = "bad\0root",
                Name = "Foo.dll",
                ManifestSha256 = manifestSha256!,
                ApprovedAtUtc = DateTime.UtcNow,
                ApprovedBy = "admin"
            }
        ];
        registry.SaveState(state);

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.MissingManifest,
            "a malformed persisted approval root is skipped like every other invalid entry");
    }

    /// <summary>
    /// Verify directory should fail when manifest malformed.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldFail_WhenManifestMalformed()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        File.WriteAllText(Path.Combine(pluginDir, PluginIntegrityVerifier.ManifestFileName), "{ not json");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.InvalidManifest);
        result.Error.Should().NotBeNullOrEmpty();
    }

    /// <summary>
    /// Verify file should fail when sidecar missing.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenSidecarMissing()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.MissingManifest);
        result.ComputedManifestSha256.Should().MatchRegex("^[0-9a-f]{64}$");
        result.ArtifactPath.Should().Be(dllPath);
    }

    /// <summary>
    /// Verify file should succeed with valid sidecar.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WithValidSidecar()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        var hash = sut.ComputeFileSha256(dllPath);
        File.WriteAllText(
            dllPath + PluginIntegrityVerifier.SidecarSuffix,
            "{\n  \"formatVersion\": 1,\n  \"files\": [\n    { \"path\": \"Foo.dll\", \"sha256\": \"" + hash + "\" }\n  ]\n}\n");

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.Verified);
    }

    /// <summary>
    /// Verify file should succeed when flat dll approved.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WhenFlatDllApproved()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.ApproveArtifact(dllPath, "admin");

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.Approved);
    }

    /// <summary>
    /// Verify file should succeed when flat dll approved in base directory root.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldSucceed_WhenFlatDllApprovedInBaseDirectoryRoot()
    {
        using var workspace = new TempWorkspace();
        var otherRoot = Directory.CreateDirectory(Path.Combine(workspace.Root, "other-plugins")).FullName;
        var dllPath = Path.Combine(otherRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.ApproveArtifact(dllPath, "admin");

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.Approved);
        var state = CreateRegistry(workspace).LoadState();
        state.IntegrityApprovals.Should().ContainSingle(e =>
            string.Equals(Path.GetFullPath(e.Root), otherRoot, StringComparison.OrdinalIgnoreCase)
            && e.Name == "Foo.dll");
    }

    /// <summary>
    /// Verify file should fail when approval root differs.
    /// </summary>
    [Fact]
    public void VerifyFile_ShouldFail_WhenApprovalRootDiffers()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Foo.dll");
        File.WriteAllText(dllPath, "assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        var manifestSha256 = sut.ComputeArtifactManifestHash(dllPath);
        manifestSha256.Should().NotBeNull();

        var registry = CreateRegistry(workspace);
        var state = registry.LoadState();
        state.IntegrityApprovals =
        [
            new PluginIntegrityApprovalEntry
            {
                Root = Path.Combine(workspace.Root, "elsewhere"),
                Name = "Foo.dll",
                ManifestSha256 = manifestSha256!,
                ApprovedAtUtc = DateTime.UtcNow,
                ApprovedBy = "admin"
            }
        ];
        registry.SaveState(state);

        var result = sut.VerifyFile(dllPath);

        result.Kind.Should().Be(PluginIntegrityKind.MissingManifest, "approvals are bound to the artifact's root");
    }

    /// <summary>
    /// Verify permissions on startup should not warn when plugin root restrictive.
    /// </summary>
    [Fact]
    public void VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive()
    {
        Assert.SkipUnless(!OperatingSystem.IsWindows(), "Unix file modes are not supported on Windows.");
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(workspace.PluginRoot,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead | UnixFileMode.GroupExecute);
        }
        var logger = new RecordingLogger<PluginIntegrityVerifier>();
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root, verifyPermissionsOnStartup: true, logger: logger);

        sut.VerifyDirectory(pluginDir);

        logger.Entries.Should().NotContain(e => e.Level == LogLevel.Warning);
    }

    /// <summary>
    /// Verify permissions on startup should warn when group or others writable.
    /// </summary>
    [Fact]
    public void VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable()
    {
        Assert.SkipUnless(!OperatingSystem.IsWindows(), "Unix file modes are not supported on Windows.");
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(workspace.PluginRoot,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute);
        }
        var logger = new RecordingLogger<PluginIntegrityVerifier>();
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root, verifyPermissionsOnStartup: true, logger: logger);

        sut.VerifyDirectory(pluginDir);

        logger.Contains(LogLevel.Warning, "writable by group or others").Should().BeTrue();
    }

    /// <summary>
    /// Verify permissions on startup should skip check when option disabled.
    /// </summary>
    [Fact]
    public void VerifyPermissionsOnStartup_ShouldSkipCheck_WhenOptionDisabled()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var logger = new RecordingLogger<PluginIntegrityVerifier>();
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root, verifyPermissionsOnStartup: false, logger: logger);

        sut.VerifyDirectory(pluginDir);

        logger.Entries.Should().NotContain(e =>
            e.Level == LogLevel.Warning && e.Message.Contains("writable by group or others", StringComparison.Ordinal));
    }

    /// <summary>
    /// Write manifest then verify round trips.
    /// </summary>
    [Fact]
    public void WriteManifest_ThenVerify_RoundTrips()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        var manifestSha256 = sut.WriteManifest(pluginDir);

        manifestSha256.Should().MatchRegex("^[0-9a-f]{64}$");
        File.Exists(Path.Combine(pluginDir, PluginIntegrityVerifier.ManifestFileName)).Should().BeTrue();
        sut.VerifyDirectory(pluginDir).Kind.Should().Be(PluginIntegrityKind.Verified);
    }

    /// <summary>
    /// Verify directory should succeed when artifact approved.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldSucceed_WhenArtifactApproved()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.ApproveArtifact(pluginDir, "admin");

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.Approved);
    }

    /// <summary>
    /// Verify directory should fail when artifact changed after approval.
    /// </summary>
    [Fact]
    public void VerifyDirectory_ShouldFail_WhenArtifactChangedAfterApproval()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        sut.ApproveArtifact(pluginDir, "admin");
        File.WriteAllText(Path.Combine(pluginDir, "Foo.dll"), "tampered");

        var result = sut.VerifyDirectory(pluginDir);

        result.Kind.Should().Be(PluginIntegrityKind.MissingManifest,
            "the computed manifest hash no longer matches the approved hash");
    }

    /// <summary>
    /// Approve artifact should persist approval entry.
    /// </summary>
    [Fact]
    public void ApproveArtifact_ShouldPersistApprovalEntry()
    {
        using var workspace = new TempWorkspace();
        var pluginDir = CreatePluginDirectory(workspace, "Foo");
        var dllPath = Path.Combine(workspace.PluginRoot, "Flat.dll");
        File.WriteAllText(dllPath, "flat-assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        sut.ApproveArtifact(pluginDir, "admin");
        sut.ApproveArtifact(dllPath, "admin");

        var state = CreateRegistry(workspace).LoadState();
        state.IntegrityApprovals.Should().HaveCount(2);
        state.IntegrityApprovals.Should().Contain(e =>
            e.Name == "Foo" && e.ApprovedBy == "admin" && e.ManifestSha256.Length == 64
            && string.Equals(Path.GetFullPath(e.Root), workspace.PluginRoot, StringComparison.OrdinalIgnoreCase));
        state.IntegrityApprovals.Should().Contain(e => e.Name == "Flat.dll");

        // Re-approval of the same artifact upserts instead of duplicating the entry.
        sut.ApproveArtifact(pluginDir, "admin");
        CreateRegistry(workspace).LoadState().IntegrityApprovals.Should().HaveCount(2);
    }

    /// <summary>
    /// Approve artifact should persist the expected hash when it matches the artifact.
    /// </summary>
    [Fact]
    public void ApproveArtifact_ShouldPersistExpectedHash_WhenMatching()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Flat.dll");
        File.WriteAllText(dllPath, "flat-assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);
        var displayedHash = sut.ComputeArtifactManifestHash(dllPath);

        sut.ApproveArtifact(dllPath, "admin", displayedHash);

        var state = CreateRegistry(workspace).LoadState();
        state.IntegrityApprovals.Should().ContainSingle(e =>
            e.Name == "Flat.dll" && e.ManifestSha256 == displayedHash,
            "the persisted hash must be exactly the fingerprint the administrator compared");
    }

    /// <summary>
    /// Approve artifact should throw instead of persisting a different hash than the one the
    /// administrator was shown.
    /// </summary>
    [Fact]
    public void ApproveArtifact_ShouldThrow_WhenExpectedHashDiffers()
    {
        using var workspace = new TempWorkspace();
        var dllPath = Path.Combine(workspace.PluginRoot, "Flat.dll");
        File.WriteAllText(dllPath, "flat-assembly");
        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        var act = () => sut.ApproveArtifact(dllPath, "admin", new string('0', 64));

        act.Should().Throw<InvalidOperationException>(
            "a changed artifact must not be approved under a hash that was never displayed");
        CreateRegistry(workspace).LoadState().IntegrityApprovals.Should().BeEmpty();
    }

    /// <summary>
    /// Approve artifact should keep every approval when several artifacts are approved
    /// concurrently — the state mutation must not lose updates.
    /// </summary>
    [Fact]
    public async Task ApproveArtifact_ShouldNotLoseConcurrentApprovals()
    {
        using var workspace = new TempWorkspace();
        var artifactPaths = Enumerable.Range(1, 6)
            .Select(i => Path.Combine(workspace.PluginRoot, $"Flat{i}.dll"))
            .ToList();
        foreach (var artifactPath in artifactPaths)
        {
            File.WriteAllText(artifactPath, "flat-assembly-" + Path.GetFileName(artifactPath));
        }

        var sut = IntegrityTestHelpers.CreateVerifier(workspace.Root);

        await Task.WhenAll(artifactPaths.Select(path => Task.Run(() => sut.ApproveArtifact(path, "admin"))));

        var approvals = CreateRegistry(workspace).LoadState().IntegrityApprovals;
        approvals.Should().HaveCount(artifactPaths.Count,
            "every concurrent approval must survive in the persisted state");
        approvals.Select(e => e.Name).Should().BeEquivalentTo(artifactPaths.Select(Path.GetFileName));
    }

    private static string CreatePluginDirectory(TempWorkspace workspace, string name)
    {
        var pluginDir = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, name)).FullName;
        File.WriteAllText(Path.Combine(pluginDir, $"{name}.dll"), "assembly-content");
        return pluginDir;
    }
}
