using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Data;
using Rezepte.Web.Entities;
using Rezepte.Web.Services.Import.Plugins;
using System.Diagnostics;
using System.Text;
using Xunit;

namespace Rezepte.Tests.Services.Import;

/// <summary>
/// Class representing the plugin manager tests.
/// </summary>
public sealed class PluginManagerTests
{
    /// <summary>
    /// Initialize async should discover external plugin directly under plugins.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldDiscoverExternalPluginDirectlyUnderPlugins()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
        plugin.Enabled.Should().BeTrue();
    }

    /// <summary>
    /// Initialize async should discover external plugin from subfolder with adjacent abstractions assembly.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldDiscoverExternalPluginFromSubfolderWithAdjacentAbstractionsAssembly()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(pluginFolder);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
        plugin.Error.Should().BeNull();
    }

    /// <summary>
    /// Initialize async should discover external plugin from application base directory.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldDiscoverExternalPluginFromApplicationBaseDirectory()
    {
        using var workspace = PluginWorkspace.CreateWithoutPluginRoot();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(
            workspace.ApplicationDirectory,
            "plugins",
            $"Rezepte.Tests.PluginFixture.{Guid.NewGuid():N}")).FullName;

        workspace.CopyFixturePlugin(pluginFolder);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, applicationDirectory: workspace.ApplicationDirectory).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
        plugin.Error.Should().BeNull();
    }

    /// <summary>
    /// Initialize async should mark broken dll as load failed.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldMarkBrokenDllAsLoadFailed()
    {
        using var workspace = PluginWorkspace.Create();
        File.WriteAllText(Path.Combine(workspace.PluginRoot, "Broken.dll"), "not a managed assembly");
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("loadfailed:Broken");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.LoadFailed);
        plugin.Enabled.Should().BeFalse();
        plugin.Error.Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// Initialize async should ignore adjacent contract assembly without plugin.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreAdjacentContractAssemblyWithoutPlugin()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyOutputAssembly("Rezepte.Import.Abstractions.dll", workspace.PluginRoot);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("incompatible:Rezepte.Import.Abstractions");
        plugin.Should().BeNull();
    }

    /// <summary>
    /// Initialize async should discover productive external import plugins.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldDiscoverProductiveExternalImportPlugins()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyProductivePlugins();
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var pluginIds = await db.PluginSettings
            .AsNoTracking()
            .Where(p => p.Status == PluginStatus.Loaded)
            .OrderBy(p => p.PluginId)
            .Select(p => p.PluginId)
            .ToListAsync();

        pluginIds.Should().Contain([
            "ai-foto",
            "ai-url",
            "backup"
        ]);
    }

    /// <summary>
    /// Initialize async should load published external chefkoch plugin without adjacent contract assembly.
    /// </summary>
    [Fact]
    [Trait(TestCategories.Category, TestCategories.OsInterface)]
    public async Task InitializeAsync_ShouldLoadPublishedExternalChefkochPluginWithoutAdjacentContractAssembly()
    {
        if (!PluginWorkspace.ExternalPluginRepositoryExists())
        {
            return;
        }

        using var workspace = PluginWorkspace.Create();
        workspace.PublishExternalPlugin("Rezepte.Import.Plugins.Chefkoch");
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("chefkoch");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
        plugin.Enabled.Should().BeTrue();

        var handlers = await sut.GetActiveHandlersAsync(scope.ServiceProvider);
        var chefkoch = handlers.Should().ContainSingle(h => h.Plugin.Id == "chefkoch").Subject;
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(PluginWorkspace.ReadChefkochFixture()));
        (await chefkoch.Handler.CanHandleAsync(stream, "chefkoch-recipe.html")).Should().BeTrue();
        stream.Position = 0;
        var result = await chefkoch.Handler.HandleAsync(stream, "chefkoch-recipe.html", null, "cookbook-1", "user-1");
        result.Success.Should().BeTrue();
        result.ImportedRecipes.Should().NotBeNull();
        result.ImportedRecipes!.Should().ContainSingle(r => r.Title == "Chefkoch-Demo-Rezept");
    }

    /// <summary>
    /// Initialize async should load all published external online plugins without adjacent contract assembly.
    /// </summary>
    [Fact]
    [Trait(TestCategories.Category, TestCategories.OsInterface)]
    public async Task InitializeAsync_ShouldLoadAllPublishedExternalOnlinePluginsWithoutAdjacentContractAssembly()
    {
        if (!PluginWorkspace.ExternalPluginRepositoryExists())
        {
            return;
        }

        using var workspace = PluginWorkspace.Create();
        foreach (var pluginProject in PluginWorkspace.ExternalOnlinePluginProjects)
        {
            workspace.PublishExternalPlugin(pluginProject);
        }

        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var pluginIds = await db.PluginSettings
            .AsNoTracking()
            .Where(p => p.Status == PluginStatus.Loaded)
            .OrderBy(p => p.PluginId)
            .Select(p => p.PluginId)
            .ToListAsync();

        pluginIds.Should().Contain([
            "chefkoch",
            "fifth-source",
            "fourth-source",
            "second-source",
            "sixth-source",
            "third-source"
        ]);

        var handlers = await sut.GetActiveHandlersAsync(scope.ServiceProvider);
        handlers.Select(h => h.Plugin.Id).Should().Contain([
            "chefkoch",
            "fifth-source",
            "fourth-source",
            "second-source",
            "sixth-source",
            "third-source"
        ]);

        foreach (var pluginProject in PluginWorkspace.ExternalOnlinePluginProjects)
        {
            File.Exists(Path.Combine(workspace.PluginRoot, pluginProject, "Rezepte.Import.Abstractions.dll")).Should().BeFalse();
        }
    }

    /// <summary>
    /// Initialize async should use default priority for initial order.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldUseDefaultPriorityForInitialOrder()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyProductivePlugins();
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var pluginIds = await db.PluginSettings
            .AsNoTracking()
            .Where(p => p.Status == PluginStatus.Loaded)
            .OrderBy(p => p.OrderIndex)
            .Select(p => p.PluginId)
            .ToListAsync();

        pluginIds.Should().EndWith(["ai-foto", "ai-url"]);
        pluginIds.Where(id => id.StartsWith("ai-", StringComparison.Ordinal)).Should().HaveCount(2);
    }

    /// <summary>
    /// Initialize async should mark plugin with invalid handler type as incompatible.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldMarkPluginWithInvalidHandlerTypeAsIncompatible()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("invalid-handler-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Incompatible);
        plugin.Enabled.Should().BeFalse();
        plugin.Error.Should().Be("Configured handler type does not implement IImportHandler.");
    }

    /// <summary>
    /// Initialize async should keep existing order and append new plugins.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldKeepExistingOrderAndAppendNewPlugins()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        workspace.CopyProductivePlugins();
        var provider = CreateServices(workspace.ContentRoot, out var sut);

        await using (var seedScope = provider.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<RezepteDbContext>();
            db.PluginSettings.Add(CreateSetting("existing-plugin", 10, PluginStatus.Missing));
            await db.SaveChangesAsync();
        }

        await sut.InitializeAsync();

        await using var verifyScope = provider.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var existing = await verifyDb.PluginSettings.FindAsync("existing-plugin");
        var added = await verifyDb.PluginSettings.FindAsync("external-test-plugin");
        var aiFoto = await verifyDb.PluginSettings.FindAsync("ai-foto");
        var aiUrl = await verifyDb.PluginSettings.FindAsync("ai-url");
        existing!.OrderIndex.Should().Be(10);
        added!.OrderIndex.Should().BeGreaterThan(existing.OrderIndex);
        aiFoto!.OrderIndex.Should().BeGreaterThan(existing.OrderIndex);
        aiUrl!.OrderIndex.Should().BeGreaterThan(existing.OrderIndex);
    }

    /// <summary>
    /// Initialize async should mark previously configured plugin as missing.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldMarkPreviouslyConfiguredPluginAsMissing()
    {
        using var workspace = PluginWorkspace.Create();
        var provider = CreateServices(workspace.ContentRoot, out var sut);

        await using (var seedScope = provider.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<RezepteDbContext>();
            db.PluginSettings.Add(CreateSetting("vanished-plugin", 0, PluginStatus.Loaded));
            await db.SaveChangesAsync();
        }

        await sut.InitializeAsync();

        await using var verifyScope = provider.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var missing = await verifyDb.PluginSettings.FindAsync("vanished-plugin");
        missing!.Status.Should().Be(PluginStatus.Missing);
        missing.Error.Should().Be("Plugin was not found during startup discovery.");
    }

    /// <summary>
    /// Initialize async should recreate plugin setting after removal.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldRecreatePluginSettingAfterRemoval()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        var provider = CreateServices(workspace.ContentRoot, out var sut);

        await sut.InitializeAsync();

        await using (var removalScope = provider.CreateAsyncScope())
        {
            var db = removalScope.ServiceProvider.GetRequiredService<RezepteDbContext>();
            var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
            plugin.Should().NotBeNull();
            db.PluginSettings.Remove(plugin!);
            db.PluginSettings.Add(CreateSetting("remaining-plugin", 10, PluginStatus.Loaded));
            await db.SaveChangesAsync();
        }

        var beforeRediscovery = DateTime.UtcNow;
        await sut.InitializeAsync();

        await using var verifyScope = provider.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var recreated = await verifyDb.PluginSettings.FindAsync("external-test-plugin");
        recreated.Should().NotBeNull();
        recreated!.Status.Should().Be(PluginStatus.Loaded);
        recreated.Enabled.Should().BeTrue();
        recreated.DiscoveredAt.Should().BeOnOrAfter(beforeRediscovery);
        var maxOtherOrderIndex = await verifyDb.PluginSettings
            .Where(p => p.PluginId != "external-test-plugin")
            .MaxAsync(p => (int?)p.OrderIndex);
        recreated.OrderIndex.Should().BeGreaterThan(maxOtherOrderIndex ?? -1);
    }

    /// <summary>
    /// Initialize async should exclude directories marked for deletion.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldExcludePendingDeleteDirectories()
    {
        using var workspace = PluginWorkspace.Create();
        var markedDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Marked@v1")).FullName;
        File.WriteAllText(Path.Combine(markedDirectory, "Marked.dll"), "not a managed assembly");
        var registry = CreateRegistry(workspace.ContentRoot);
        var state = registry.LoadState();
        state.PendingDeletes.Add("Marked@v1");
        registry.SaveState(state);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        (await db.PluginSettings.FindAsync("loadfailed:Marked")).Should().BeNull("the directory marked for deletion must be excluded from discovery");
    }

    /// <summary>
    /// Initialize async should ignore the .work directory below the plugin root: work data lives
    /// at depth two or deeper, so no top-level assembly exists for discovery to pick up. The
    /// discovery result before and after placing .work leftovers is compared, because other
    /// legitimate roots (e.g. the test output plugins directory) may contribute plugin entries.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreWorkDirectory()
    {
        using var workspace = PluginWorkspace.Create();
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();

        await sut.InitializeAsync();
        var baselineIds = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();

        var workRoot = Path.Combine(
            workspace.PluginRoot,
            ".work",
            "rezepte-plugin-download",
            Guid.NewGuid().ToString("N"));
        workspace.CopyFixturePlugin(workRoot);

        await sut.InitializeAsync();

        var withWorkIds = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();
        withWorkIds.Should().BeEquivalentTo(baselineIds, "assemblies below .work must not produce any discovery entry");
    }

    /// <summary>
    /// Initialize async should select the current versioned directory.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldSelectCurrentVersionedDirectory()
    {
        using var workspace = PluginWorkspace.Create();
        var currentDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture@v0.9")).FullName;
        workspace.CopyFixturePlugin(currentDirectory);
        var newerDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture@v2.0")).FullName;
        workspace.CopyFixturePlugin(newerDirectory);
        File.WriteAllText(Path.Combine(newerDirectory, "Broken.dll"), "not a managed assembly");
        var registry = CreateRegistry(workspace.ContentRoot);
        var state = registry.LoadState();
        state.Installs.Add(new PluginInstallEntry
        {
            BaseName = "Rezepte.Tests.PluginFixture",
            DirectoryName = "Rezepte.Tests.PluginFixture@v0.9",
            ReleaseTag = "v0.9",
            SourceKey = "source-1"
        });
        registry.SaveState(state);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
        (await db.PluginSettings.FindAsync("loadfailed:Broken")).Should().BeNull("the non-current versioned directory must be excluded from discovery");
    }

    /// <summary>
    /// Initialize async should shadow the flat directory when a versioned directory exists.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldShadowFlatDirectory_WhenVersionedExists()
    {
        using var workspace = PluginWorkspace.Create();
        var flatDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        File.WriteAllText(Path.Combine(flatDirectory, "Rezepte.Tests.PluginFixture.dll"), "not a managed assembly");
        var versionedDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture@v1")).FullName;
        workspace.CopyFixturePlugin(versionedDirectory);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
        (await db.PluginSettings.FindAsync("loadfailed:Rezepte.Tests.PluginFixture")).Should().BeNull("the shadowed flat directory must be excluded from discovery");
    }

    /// <summary>
    /// Initialize async should clean pending directories on a successful initialization.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldCleanPendingDirectoriesOnSuccessfulInit()
    {
        using var workspace = PluginWorkspace.Create();
        var markedDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Old@v0.9")).FullName;
        File.WriteAllText(Path.Combine(markedDirectory, "Old.dll"), "content");
        var registry = CreateRegistry(workspace.ContentRoot);
        var state = registry.LoadState();
        state.PendingDeletes.Add("Old@v0.9");
        registry.SaveState(state);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();

        await sut.InitializeAsync();

        Directory.Exists(markedDirectory).Should().BeFalse();
        registry.LoadState().PendingDeletes.Should().BeEmpty();
    }

    /// <summary>
    /// Discover from directory should not keep assemblies loaded from temporary directory.
    /// </summary>
    [Fact]
    public void DiscoverFromDirectory_ShouldNotKeepAssembliesLoadedFromTemporaryDirectory()
    {
        using var workspace = PluginWorkspace.Create();
        var tempPluginFolder = Directory.CreateDirectory(Path.Combine(workspace.ContentRoot, "validation", "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(tempPluginFolder);
        CreateServices(workspace.ContentRoot, out var sut).Dispose();

        var descriptors = sut.DiscoverFromDirectory(Path.Combine(workspace.ContentRoot, "validation"), unloadAfterDiscovery: true);

        descriptors.Should().Contain(p => p.Id == "external-test-plugin" && p.Status == PluginStatus.Loaded);
        for (var i = 0; i < 5; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        if (IsCodeCoverageCollectorAttached())
        {
            // An attached coverlet collector retains references to every assembly it instruments,
            // which keeps collectible AssemblyLoadContexts from unloading regardless of product behavior.
            return;
        }

        AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrWhiteSpace(a.Location))
            .Select(a => a.Location)
            .Should()
            .NotContain(path => path.StartsWith(Path.Combine(workspace.ContentRoot, "validation"), StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsCodeCoverageCollectorAttached()
    {
        // Under xunit.v3's self-executing runner the "XPlat Code Coverage" collector embeds a
        // Coverlet.Core.Instrumentation.Tracker type into every instrumented assembly instead of
        // loading a "coverlet.core" assembly into the test host. The tracker retains references
        // to the instrumented modules, so collectible AssemblyLoadContexts cannot unload when it
        // is present regardless of product behavior.
        return AppDomain.CurrentDomain.GetAssemblies()
            .Any(HasEmbeddedCoverletTracker);
    }

    private static bool HasEmbeddedCoverletTracker(System.Reflection.Assembly assembly)
    {
        static bool IsCoverletTrackerType(System.Type? type) =>
            type?.FullName?.StartsWith("Coverlet.Core.Instrumentation", StringComparison.Ordinal) == true;

        try
        {
            return assembly.GetTypes().Any(t => IsCoverletTrackerType(t));
        }
        catch (System.Reflection.ReflectionTypeLoadException ex)
        {
            // GetTypes() failed only partially: the successfully loaded types are still
            // available in ex.Types, so the tracker check must inspect them instead of
            // reporting a false-negative "no tracker" for an instrumented assembly.
            return ex.Types.Any(IsCoverletTrackerType);
        }
        catch (NotSupportedException)
        {
            // Dynamic assemblies cannot enumerate types and cannot contain the
            // compiled-in tracker this guard looks for.
            return false;
        }
    }

    /// <summary>
    /// Get active handlers async should not instantiate disabled plugins.
    /// </summary>
    [Fact]
    public async Task GetActiveHandlersAsync_ShouldNotInstantiateDisabledPlugins()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        var provider = CreateServices(workspace.ContentRoot, out var sut);

        await sut.InitializeAsync();
        await using (var updateScope = provider.CreateAsyncScope())
        {
            var db = updateScope.ServiceProvider.GetRequiredService<RezepteDbContext>();
            var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
            plugin!.Enabled = false;
            await db.SaveChangesAsync();
        }

        await using var importScope = provider.CreateAsyncScope();
        var handlers = await sut.GetActiveHandlersAsync(importScope.ServiceProvider);

        handlers.Should().NotContain(h => h.Plugin.Id == "external-test-plugin");
    }

    /// <summary>
    /// Default check usability async should return usable for plugin without override.
    /// </summary>
    [Fact]
    public async Task DefaultCheckUsabilityAsync_ShouldReturnUsable_ForPluginWithoutOverride()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyProductivePlugins();
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();
        await sut.InitializeAsync();

        var results = await sut.GetPluginsUsabilityAsync(scope.ServiceProvider);

        results.Should().ContainKey("backup");
        results["backup"].IsUsable.Should().BeTrue();
        results["backup"].Issues.Should().BeEmpty();
    }

    /// <summary>
    /// Get plugins usability async should return results for loaded plugins.
    /// </summary>
    [Fact]
    public async Task GetPluginsUsabilityAsync_ShouldReturnResultsForLoadedPlugins()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyProductivePlugins();
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();
        await sut.InitializeAsync();

        var results = await sut.GetPluginsUsabilityAsync(scope.ServiceProvider);

        results.Keys.Should().Contain(["backup", "ai-foto", "ai-url"]);
    }

    /// <summary>
    /// Get plugins usability async should treat check exception as not usable.
    /// </summary>
    [Fact]
    public async Task GetPluginsUsabilityAsync_ShouldTreatCheckExceptionAsNotUsable()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut).CreateAsyncScope();
        await sut.InitializeAsync();

        var results = await sut.GetPluginsUsabilityAsync(scope.ServiceProvider);

        results.Should().ContainKey("throwing-usability-plugin");
        results["throwing-usability-plugin"].IsUsable.Should().BeFalse();
        results["throwing-usability-plugin"].Issues.Should().ContainSingle();
    }

    /// <summary>
    /// Initialize async should mark plugin as integrity failed when manifest missing.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldMarkPluginAsIntegrityFailed_WhenManifestMissing()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(pluginFolder);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var failed = await db.PluginSettings.FindAsync("integrityfailed:Rezepte.Tests.PluginFixture");
        failed.Should().NotBeNull();
        failed!.Status.Should().Be(PluginStatus.IntegrityFailed);
        failed.IntegrityFailure.Should().Be(PluginIntegrityKind.MissingManifest);
        failed.IntegrityArtifactPath.Should().Be(pluginFolder);
        failed.IntegrityManifestSha256.Should().MatchRegex("^[0-9a-f]{64}$");
        (await db.PluginSettings.FindAsync("external-test-plugin")).Should().BeNull("a failed artifact must not produce a loadable plugin entry");
        var handlers = await sut.GetActiveHandlersAsync(scope.ServiceProvider);
        handlers.Should().BeEmpty("a failed artifact must not produce import handlers");
    }

    /// <summary>
    /// Initialize async should mark plugin as integrity failed when file tampered.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldMarkPluginAsIntegrityFailed_WhenFileTampered()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(pluginFolder);
        workspace.WriteManifestFor(pluginFolder);
        await File.AppendAllTextAsync(Path.Combine(pluginFolder, "Rezepte.Tests.PluginFixture.dll"), "tampered");
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var failed = await db.PluginSettings.FindAsync("integrityfailed:Rezepte.Tests.PluginFixture");
        failed.Should().NotBeNull();
        failed!.Status.Should().Be(PluginStatus.IntegrityFailed);
        failed.IntegrityFailure.Should().Be(PluginIntegrityKind.HashMismatch);
        (await db.PluginSettings.FindAsync("external-test-plugin")).Should().BeNull();
    }

    /// <summary>
    /// Initialize async should load plugin when manifest matches.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadPlugin_WhenManifestMatches()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(pluginFolder);
        workspace.WriteManifestFor(pluginFolder);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
        plugin.IntegrityFailure.Should().BeNull();
    }

    /// <summary>
    /// Initialize async should load approved plugin when artifact approved.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadApprovedPlugin_WhenArtifactApproved()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(pluginFolder);
        IntegrityTestHelpers.CreateVerifier(workspace.ContentRoot).ApproveArtifact(pluginFolder, "admin");
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
    }

    /// <summary>
    /// Initialize async should load with warning in audit mode.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadWithWarning_InAuditMode()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(pluginFolder);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Audit).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded, "audit mode loads despite verification failure");
        plugin.IntegrityFailure.Should().Be(PluginIntegrityKind.MissingManifest,
            "the audit failure kind is surfaced on the plugin entry for a localized warning");
        plugin.Error.Should().BeNull(
            "the raw verifier text is not written to the entry — the UI localizes the failure kind");
    }

    /// <summary>
    /// Initialize async should reject flat dll without sidecar.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldRejectFlatDll_WithoutSidecar()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var failed = await db.PluginSettings.FindAsync("integrityfailed:Rezepte.Tests.PluginFixture");
        failed.Should().NotBeNull();
        failed!.Status.Should().Be(PluginStatus.IntegrityFailed);
        failed.IntegrityFailure.Should().Be(PluginIntegrityKind.MissingManifest);
        (await db.PluginSettings.FindAsync("external-test-plugin")).Should().BeNull();
    }

    /// <summary>
    /// Initialize async should load flat dll with valid sidecar.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldLoadFlatDll_WithValidSidecar()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        workspace.WriteFlatSidecarFor(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture.dll"));
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var plugin = await db.PluginSettings.FindAsync("external-test-plugin");
        plugin.Should().NotBeNull();
        plugin!.Status.Should().Be(PluginStatus.Loaded);
    }

    /// <summary>
    /// Initialize async should ignore flat known dependency assembly when integrity enforced.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreFlatKnownDependencyAssembly_WhenIntegrityEnforced()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyOutputAssembly("Rezepte.Import.Abstractions.dll", workspace.PluginRoot);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var entries = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();
        entries.Should().NotContain(id => id.Contains("Abstractions", StringComparison.Ordinal),
            "the contract assembly is dropped before integrity verification produces an entry");
    }

    /// <summary>
    /// Initialize async should ignore directory containing only known dependency assembly when integrity enforced.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreDirectoryContainingOnlyKnownDependencyAssembly_WhenIntegrityEnforced()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "ContractOnly")).FullName;
        workspace.CopyOutputAssembly("Rezepte.Import.Abstractions.dll", pluginFolder);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var entries = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();
        entries.Should().NotContain(id => id.Contains("ContractOnly", StringComparison.Ordinal)
            || id.Contains("Abstractions", StringComparison.Ordinal),
            "a directory whose only candidate is the contract assembly produces no entry");
    }

    /// <summary>
    /// Initialize async should ignore work directory when integrity enforced.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreWorkDirectory_WhenIntegrityEnforced()
    {
        using var workspace = PluginWorkspace.Create();
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();

        await sut.InitializeAsync();
        var baselineIds = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();

        var workDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, ".work")).FullName;
        workspace.CopyFixturePlugin(workDirectory);

        await sut.InitializeAsync();

        var withWorkIds = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();
        withWorkIds.Should().BeEquivalentTo(baselineIds, "assemblies directly below .work must produce no entry under enforced integrity");
    }

    /// <summary>
    /// Initialize async should ignore arbitrary dot directory when integrity enforced.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreArbitraryDotDirectory_WhenIntegrityEnforced()
    {
        using var workspace = PluginWorkspace.Create();
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();

        await sut.InitializeAsync();
        var baselineIds = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();

        var hiddenDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, ".hidden")).FullName;
        workspace.CopyFixturePlugin(hiddenDirectory);

        await sut.InitializeAsync();

        var withHiddenIds = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();
        withHiddenIds.Should().BeEquivalentTo(baselineIds, "dot-prefixed directories are no plugin locations and are not enumerated");
    }

    /// <summary>
    /// Initialize async should clear the integrity fields when a previously failed
    /// integrityfailed entry turns missing after its artifact was approved.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldClearIntegrityFields_WhenApprovedEntryTurnsMissing()
    {
        using var workspace = PluginWorkspace.Create();
        var pluginFolder = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture")).FullName;
        workspace.CopyFixturePlugin(pluginFolder);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();

        await sut.InitializeAsync();
        var failed = await db.PluginSettings.FindAsync("integrityfailed:Rezepte.Tests.PluginFixture");
        failed.Should().NotBeNull();
        failed!.IntegrityFailure.Should().Be(PluginIntegrityKind.MissingManifest);

        IntegrityTestHelpers.CreateVerifier(workspace.ContentRoot).ApproveArtifact(pluginFolder, "admin");
        await sut.ReloadAsync();

        await db.Entry(failed).ReloadAsync();
        failed.Status.Should().Be(PluginStatus.Missing,
            "the integrityfailed entry is no longer discovered once the artifact loads");
        failed.IntegrityFailure.Should().BeNull("integrity fields are nulled outside the IntegrityFailed status");
        failed.IntegrityArtifactPath.Should().BeNull();
        failed.IntegrityManifestSha256.Should().BeNull();
        var loaded = await db.PluginSettings.FindAsync("external-test-plugin");
        loaded!.Status.Should().Be(PluginStatus.Loaded);
    }

    /// <summary>
    /// Initialize async should ignore a dot directory in the application base directory
    /// plugins root, not only in the managed content root.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot()
    {
        using var workspace = PluginWorkspace.CreateWithoutPluginRoot();
        var hiddenDirectory = Directory.CreateDirectory(Path.Combine(
            workspace.ApplicationDirectory,
            "plugins",
            $".hidden-{Guid.NewGuid():N}")).FullName;

        workspace.CopyFixturePlugin(hiddenDirectory);
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce, workspace.ApplicationDirectory).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var entries = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();
        entries.Should().NotContain(id => id.Contains(Path.GetFileName(hiddenDirectory), StringComparison.Ordinal)
            || id.Contains("external-test-plugin", StringComparison.Ordinal),
            "dot-prefixed directories are excluded in every plugin root, managed or not");
    }

    /// <summary>
    /// Initialize async should ignore candidateless directory when integrity enforced.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldIgnoreCandidatelessDirectory_WhenIntegrityEnforced()
    {
        using var workspace = PluginWorkspace.Create();
        var emptyDirectory = Directory.CreateDirectory(Path.Combine(workspace.PluginRoot, "NoAssemblies")).FullName;
        File.WriteAllText(Path.Combine(emptyDirectory, "readme.txt"), "no assemblies here");
        await using var scope = CreateServices(workspace.ContentRoot, out var sut, PluginIntegrityMode.Enforce).CreateAsyncScope();

        await sut.InitializeAsync();

        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var entries = await db.PluginSettings
            .AsNoTracking()
            .Select(p => p.PluginId)
            .ToListAsync();
        entries.Should().NotContain(id => id.Contains("NoAssemblies", StringComparison.Ordinal),
            "a directory without assembly candidates produces neither a descriptor nor an integrity failure");
    }

    /// <summary>
    /// The plugin load context should reject a resolved dependency path that the verified
    /// integrity scope does not allow, instead of loading unverified bytes.
    /// </summary>
    [Fact]
    public void LoadContext_ShouldRejectResolvedPathOutsideVerifiedScope()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        var pluginPath = Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture.dll");
        // A deps.json next to the plugin steers the resolver to a sibling dependency file —
        // the integrity scope guard denies it, so resolution must fail instead of loading it.
        WriteDepsJson(pluginPath, "Dep", "Dep.dll");
        File.Copy(
            Path.Combine(AppContext.BaseDirectory, "Rezepte.Import.Abstractions.dll"),
            Path.Combine(workspace.PluginRoot, "Dep.dll"));
        // The runtime translates exceptions thrown inside a load callback into a generic
        // FileLoadException, so the recording guard is the observable that proves the
        // denial happened in our code path.
        var deniedPaths = new List<string>();
        var context = CreatePluginLoadContext(
            pluginPath,
            path =>
            {
                deniedPaths.Add(path);
                return false;
            });

        var act = () => context.LoadFromAssemblyName(new System.Reflection.AssemblyName("Dep"));

        act.Should().Throw<FileLoadException>(
            "a dependency outside the integrity-verified scope must not be loaded");
        deniedPaths.Should().ContainSingle(p => p.EndsWith("Dep.dll", StringComparison.Ordinal),
            "the scope guard must inspect the deps.json-resolved path before it is loaded");
    }

    /// <summary>
    /// The plugin load context should load a resolved dependency that the verified scope
    /// allows.
    /// </summary>
    [Fact]
    public void LoadContext_ShouldLoadResolvedPathInsideVerifiedScope()
    {
        using var workspace = PluginWorkspace.Create();
        workspace.CopyFixturePlugin(workspace.PluginRoot);
        var pluginPath = Path.Combine(workspace.PluginRoot, "Rezepte.Tests.PluginFixture.dll");
        WriteDepsJson(pluginPath, "FluentAssertions", "FluentAssertions.dll");
        // The resolved assembly must carry the requested simple name: the runtime validates
        // the identity of a path-resolved assembly, so a real matching dependency is needed.
        File.Copy(
            Path.Combine(AppContext.BaseDirectory, "FluentAssertions.dll"),
            Path.Combine(workspace.PluginRoot, "FluentAssertions.dll"));
        var context = CreatePluginLoadContext(pluginPath, _ => true);

        var assembly = context.LoadFromAssemblyName(new System.Reflection.AssemblyName("FluentAssertions"));

        assembly.Should().NotBeNull();
        assembly.GetName().Name.Should().Be("FluentAssertions");
    }

    // Writes a minimal deps.json next to the plugin assembly so the
    // AssemblyDependencyResolver maps the dependency name onto the dependency file inside the
    // plugin directory — the steering path a manifest-bound deps.json can take in production.
    private static void WriteDepsJson(string pluginPath, string depName, string depFileName)
    {
        var fixtureDepsJson = Path.Combine(
            AppContext.BaseDirectory,
            Path.GetFileNameWithoutExtension(pluginPath) + ".deps.json");
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(fixtureDepsJson));
        var runtimeTarget = document.RootElement.GetProperty("runtimeTarget").GetProperty("name").GetString()!;
        var pluginName = Path.GetFileNameWithoutExtension(pluginPath);
        var pluginFileName = Path.GetFileName(pluginPath);
        File.WriteAllText(
            Path.ChangeExtension(pluginPath, ".deps.json"),
            $$"""
            {
              "runtimeTarget": { "name": "{{runtimeTarget}}", "signature": "" },
              "targets": {
                "{{runtimeTarget}}": {
                  "{{pluginName}}/1.0.0": {
                    "dependencies": { "{{depName}}": "1.0.0" },
                    "runtime": { "{{pluginFileName}}": {} }
                  },
                  "{{depName}}/1.0.0": {
                    "runtime": { "{{depFileName}}": {} }
                  }
                }
              },
              "libraries": {
                "{{pluginName}}/1.0.0": { "type": "project", "serviceable": false, "sha512": "" },
                "{{depName}}/1.0.0": { "type": "project", "serviceable": false, "sha512": "" }
              }
            }
            """);
    }

    // PluginLoadContext is a private nested type; the test reaches it through reflection so
    // the resolution guard can be exercised without widening the production surface.
    private static System.Runtime.Loader.AssemblyLoadContext CreatePluginLoadContext(string pluginPath, Func<string, bool>? isResolvedPathAllowed)
    {
        var contextType = typeof(PluginManager).GetNestedType("PluginLoadContext", System.Reflection.BindingFlags.NonPublic)!;
        return (System.Runtime.Loader.AssemblyLoadContext)Activator.CreateInstance(contextType, pluginPath, false, isResolvedPathAllowed)!;
    }

    private static ServiceProvider CreateServices(string contentRoot, out PluginManager manager, string integrityMode = PluginIntegrityMode.Disabled, string? applicationDirectory = null)
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<RezepteDbContext>(options => options.UseInMemoryDatabase(databaseName));
        var environment = new TestHostEnvironment(contentRoot);
        services.AddSingleton<IHostEnvironment>(environment);
        services.AddLogging();
        services.AddSingleton<PluginManager>();

        var provider = services.BuildServiceProvider();
        manager = new PluginManager(
            provider.GetRequiredService<IServiceScopeFactory>(),
            environment,
            new PluginDirectoryRegistry(environment, NullLogger<PluginDirectoryRegistry>.Instance),
            IntegrityTestHelpers.CreateVerifier(contentRoot, integrityMode),
            NullLogger<PluginManager>.Instance,
            applicationDirectory);
        return provider;
    }

    private static PluginDirectoryRegistry CreateRegistry(string contentRoot)
        => new(new TestHostEnvironment(contentRoot), NullLogger<PluginDirectoryRegistry>.Instance);

    private static PluginSetting CreateSetting(string pluginId, int orderIndex, string status)
    {
        return new PluginSetting
        {
            PluginId = pluginId,
            DisplayName = pluginId,
            AssemblyName = "TestAssembly",
            TypeName = "TestHandler",
            Enabled = true,
            OrderIndex = orderIndex,
            Status = status,
            DiscoveredAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow
        };
    }

    private sealed class TestHostEnvironment(string contentRoot) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Rezepte.Tests";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(contentRoot);
    }

    private sealed class PluginWorkspace : IDisposable
    {
        private PluginWorkspace(string contentRoot)
        {
            ContentRoot = contentRoot;
            PluginRoot = Directory.CreateDirectory(Path.Combine(contentRoot, "plugins")).FullName;
        }

        private string? _applicationDirectory;

        public string ContentRoot { get; }
        public string PluginRoot { get; }

        /// <summary>
        /// Gets a fresh, unique application base directory below the system temp directory,
        /// distinct from <see cref="ContentRoot"/>. Created lazily on first access and removed
        /// again by <see cref="Dispose"/>, so tests that need their own application directory
        /// (as opposed to the managed content root) do not each repeat the same temp-directory
        /// setup and teardown.
        /// </summary>
        public string ApplicationDirectory =>
            _applicationDirectory ??= Path.Combine(Path.GetTempPath(), "rezepte-plugin-app-dir-tests", Guid.NewGuid().ToString("N"));
        public static IReadOnlyList<string> ExternalOnlinePluginProjects { get; } =
        [
            "Rezepte.Import.Plugins.Chefkoch",
            "Rezepte.Import.Plugins.SecondSource",
            "Rezepte.Import.Plugins.ThirdSource",
            "Rezepte.Import.Plugins.FourthSource",
            "Rezepte.Import.Plugins.FifthSource",
            "Rezepte.Import.Plugins.SixthSource"
        ];

        public static PluginWorkspace Create()
        {
            return new PluginWorkspace(Path.Combine(Path.GetTempPath(), "rezepte-plugin-tests", Guid.NewGuid().ToString("N")));
        }

        public static PluginWorkspace CreateWithoutPluginRoot()
        {
            var workspace = new PluginWorkspace(Path.Combine(Path.GetTempPath(), "rezepte-plugin-tests", Guid.NewGuid().ToString("N")));
            TempDirectoryCleanup.DeleteBestEffort(workspace.PluginRoot);
            return workspace;
        }

        public void CopyFixturePlugin(string targetDirectory)
        {
            Directory.CreateDirectory(targetDirectory);
            CopyOutputAssembly("Rezepte.Tests.PluginFixture.dll", targetDirectory);
            CopyOutputAssembly("Rezepte.Import.Abstractions.dll", targetDirectory);
        }

        public string WriteManifestFor(string targetDirectory)
        {
            return IntegrityTestHelpers.CreateVerifier(ContentRoot).WriteManifest(targetDirectory);
        }

        public string WriteFlatSidecarFor(string dllPath)
        {
            var hash = IntegrityTestHelpers.CreateVerifier(ContentRoot).ComputeFileSha256(dllPath);
            var manifest = "{\n  \"formatVersion\": 1,\n  \"files\": [\n    { \"path\": \"" + Path.GetFileName(dllPath) + "\", \"sha256\": \"" + hash + "\" }\n  ]\n}\n";
            var sidecarPath = dllPath + PluginIntegrityVerifier.SidecarSuffix;
            File.WriteAllText(sidecarPath, manifest, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return sidecarPath;
        }

        public void Dispose()
        {
            TempDirectoryCleanup.DeleteBestEffort(ContentRoot);
            if (_applicationDirectory is not null)
            {
                TempDirectoryCleanup.DeleteBestEffort(_applicationDirectory);
            }
        }

        public void CopyOutputAssembly(string fileName, string targetDirectory)
        {
            var source = Path.Combine(AppContext.BaseDirectory, fileName);
            File.Exists(source).Should().BeTrue($"test fixture assembly {fileName} should be copied to the test output");
            File.Copy(source, Path.Combine(targetDirectory, fileName), overwrite: true);
        }

        public void CopyProductivePlugins()
        {
            foreach (var pluginName in new[]
            {
                "Rezepte.Import.Plugins.Backup",
                "Rezepte.Import.Plugins.AIFoto",
                "Rezepte.Import.Plugins.AIUrl"
            })
            {
                var targetDirectory = Directory.CreateDirectory(Path.Combine(PluginRoot, pluginName)).FullName;
                CopyOutputAssembly($"{pluginName}.dll", targetDirectory);
                CopyOutputAssembly("Rezepte.Import.Abstractions.dll", targetDirectory);
            }
        }

        public void PublishExternalPlugin(string projectName)
        {
            var externalRoot = GetExternalPluginRepositoryRoot();
            var projectPath = Path.Combine(
                externalRoot,
                projectName,
                $"{projectName}.csproj");
            File.Exists(projectPath).Should().BeTrue("the external plugin project should exist");

            var targetDirectory = Directory.CreateDirectory(Path.Combine(PluginRoot, projectName)).FullName;
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = "dotnet",
                ArgumentList =
                {
                    "publish",
                    projectPath,
                    "-c",
                    "Debug",
                    "-o",
                    targetDirectory,
                    "--no-self-contained"
                },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            });
            process.Should().NotBeNull();
            process!.WaitForExit();
            var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            process.ExitCode.Should().Be(0, output);

            var adjacentContract = Path.Combine(targetDirectory, "Rezepte.Import.Abstractions.dll");
            if (File.Exists(adjacentContract))
            {
                File.Delete(adjacentContract);
            }
        }

        public static string ReadChefkochFixture()
        {
            var fixturePath = Path.Combine(
                GetExternalPluginRepositoryRoot(),
                "tests",
                "fixtures",
                "chefkoch-recipe.html");
            return File.ReadAllText(fixturePath);
        }

        public static bool ExternalPluginRepositoryExists()
        {
            return Directory.Exists(GetExternalPluginRepositoryRoot());
        }

        private static string GetExternalPluginRepositoryRoot()
        {
            var configured = Environment.GetEnvironmentVariable("REZEPTE_EXTERNAL_PLUGINS_PATH");
            return string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(FindRepositoryRoot(), "external", "rezepte-import-plugins-private")
                : configured;
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "Rezepte.sln")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Could not locate repository root.");
        }
    }
}
