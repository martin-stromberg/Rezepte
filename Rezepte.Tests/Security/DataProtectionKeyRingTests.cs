using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Rezepte.Tests.TestHelpers;
using Rezepte.Tests.TestSupport;
using Rezepte.Web.Configuration;
using Rezepte.Web.Data;
using Rezepte.Web.Entities;
using Rezepte.Web.Security;
using Rezepte.Web.Services.Import.Plugins;
using Xunit;

namespace Rezepte.Tests.Security;

/// <summary>
/// Tests for the persistent, explicitly named Data Protection key ring (issue #272).
/// </summary>
public sealed class DataProtectionKeyRingTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"rezepte-keyring-{Guid.NewGuid():N}");

    /// <summary>
    /// Initializes a new instance of the <see cref="DataProtectionKeyRingTests"/> class.
    /// </summary>
    public DataProtectionKeyRingTests() => Directory.CreateDirectory(_root);

    /// <inheritdoc />
    public void Dispose() => TempDirectoryCleanup.DeleteBestEffort(_root);

    /// <summary>
    /// Without configuration the key ring lives in data-protection-keys below the content root.
    /// </summary>
    [Fact]
    public void DirectoryPath_DefaultsToDirectoryBelowContentRoot()
    {
        var keyRing = CreateKeyRing(new DataProtectionKeyRingOptions());

        keyRing.DirectoryPath.Should().Be(Path.Combine(_root, "data-protection-keys"));
        keyRing.LegacyDirectoryPath.Should().BeNull();
    }

    /// <summary>
    /// Relative paths resolve against the content root, absolute paths are kept.
    /// </summary>
    [Fact]
    public void DirectoryPath_ResolvesRelativeAgainstContentRootAndKeepsAbsolute()
    {
        var absolute = Path.Combine(_root, "elsewhere", "keys");

        CreateKeyRing(new DataProtectionKeyRingOptions { KeyRingPath = Path.Combine("data", "keys") })
            .DirectoryPath.Should().Be(Path.Combine(_root, "data", "keys"));
        CreateKeyRing(new DataProtectionKeyRingOptions { KeyRingPath = absolute, LegacyKeyRingPath = "old-keys" })
            .Should().BeEquivalentTo(new { DirectoryPath = absolute, LegacyDirectoryPath = Path.Combine(_root, "old-keys") });
    }

    /// <summary>
    /// An explicitly empty path is a configuration error.
    /// </summary>
    /// <param name="configured">The configured value.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsEmptyPath(string configured)
    {
        var act = () => CreateKeyRing(new DataProtectionKeyRingOptions { KeyRingPath = configured });

        act.Should().Throw<InvalidOperationException>().WithMessage("*DataProtection:KeyRingPath*");
    }

    /// <summary>
    /// A missing directory is created; on Unix it is restricted to the owner.
    /// </summary>
    [Fact]
    public void EnsureWritable_CreatesOwnerOnlyDirectory()
    {
        var keyRing = CreateKeyRing(new DataProtectionKeyRingOptions { KeyRingPath = Path.Combine("nested", "keys") });

        keyRing.EnsureWritable(NullLogger.Instance);

        Directory.Exists(keyRing.DirectoryPath).Should().BeTrue();
        Directory.EnumerateFileSystemEntries(keyRing.DirectoryPath).Should().BeEmpty();
        if (!OperatingSystem.IsWindows())
        {
            File.GetUnixFileMode(keyRing.DirectoryPath).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>
    /// A path that cannot be created stops the start with a message naming the setting.
    /// </summary>
    [Fact]
    public void EnsureWritable_FailsWhenDirectoryCannotBeCreated()
    {
        var blockingFile = Path.Combine(_root, "not-a-directory");
        File.WriteAllText(blockingFile, string.Empty);
        var keyRing = CreateKeyRing(new DataProtectionKeyRingOptions { KeyRingPath = Path.Combine(blockingFile, "keys") });

        var act = () => keyRing.EnsureWritable(NullLogger.Instance);

        act.Should().Throw<InvalidOperationException>().WithMessage("*DataProtection:KeyRingPath*");
    }

    /// <summary>
    /// The key ring must not be placed where static file middleware would serve it.
    /// </summary>
    /// <param name="configured">The configured value.</param>
    [Theory]
    [InlineData("wwwroot")]
    [InlineData("wwwroot/keys")]
    public void Constructor_RejectsPathInsideWebRoot(string configured)
    {
        var act = () => CreateKeyRing(new DataProtectionKeyRingOptions { KeyRingPath = configured });

        act.Should().Throw<InvalidOperationException>().WithMessage("*web root*");
    }

    /// <summary>
    /// The web root check also applies to the environment the real host registers in DI.
    /// </summary>
    [Fact]
    public async Task Startup_FailsWhenKeyRingIsInsideWebRoot()
    {
        var keyRingPath = Path.Combine("wwwroot", $"test-keys-{Guid.NewGuid():N}");
        var settings = new Dictionary<string, string?> { ["DataProtection:KeyRingPath"] = keyRingPath };
        var factory = new KeyRingWebApplicationFactory(Path.Combine(_root, "webroot.db"), settings);
        string? contentRoot = null;
        try
        {
            var act = () =>
            {
                contentRoot = factory.Server.Services.GetRequiredService<IHostEnvironment>().ContentRootPath;
            };

            act.Should().Throw<InvalidOperationException>().WithMessage("*web root*");
        }
        finally
        {
            await factory.DisposeAsync();
            var created = Path.Combine(contentRoot ?? AppContext.BaseDirectory, keyRingPath);
            TempDirectoryCleanup.DeleteBestEffort(created);
        }
    }

    /// <summary>
    /// Sibling directories whose name only starts with the web root name are allowed.
    /// </summary>
    [Fact]
    public void Constructor_AllowsSiblingOfWebRoot()
    {
        CreateKeyRing(new DataProtectionKeyRingOptions { KeyRingPath = "wwwroot-keys" })
            .DirectoryPath.Should().Be(Path.Combine(_root, "wwwroot-keys"));
    }

    /// <summary>
    /// A restored key file the service account cannot read stops the start instead of failing sign-ins later.
    /// </summary>
    [Fact]
    public void EnsureWritable_FailsWhenKeyFileIsUnreadable()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            return;
        }

        var keyRing = CreateKeyRing(new DataProtectionKeyRingOptions());
        keyRing.EnsureWritable(NullLogger.Instance);
        var keyFile = Path.Combine(keyRing.DirectoryPath, "key-restored.xml");
        File.WriteAllText(keyFile, "<key />");
        File.SetUnixFileMode(keyFile, UnixFileMode.None);

        var act = () => keyRing.EnsureWritable(NullLogger.Instance);

        act.Should().Throw<InvalidOperationException>().WithMessage("*unreadable key files*");
    }

    /// <summary>
    /// A secret protected by one host is readable by a second host with the same key ring after the first one stopped,
    /// and the key ring is bound to the application name instead of the content root.
    /// </summary>
    [Fact]
    public async Task StoredSecret_SurvivesHostRestart()
    {
        var databasePath = Path.Combine(_root, "restart.db");
        var keyRingPath = Path.Combine(_root, "keys");
        var settings = new Dictionary<string, string?> { ["DataProtection:KeyRingPath"] = keyRingPath };
        await using (var first = new KeyRingWebApplicationFactory(databasePath, settings))
        {
            await WithSecretStoreAsync(first, store => store.StoreAsync("restart", "pat-value"));
        }

        Directory.EnumerateFiles(keyRingPath, "key-*.xml").Should().ContainSingle();

        await using var second = new KeyRingWebApplicationFactory(databasePath, settings);
        string? secret = null;
        await WithSecretStoreAsync(second, async store => secret = await store.GetAsync("restart"));
        secret.Should().Be("pat-value");

        var independentProvider = DataProtectionProvider.Create(
            new DirectoryInfo(keyRingPath),
            builder => builder.SetApplicationName(DataProtectionKeyRingOptions.ApplicationName));
        var storedValue = await ReadSettingAsync(second, "plugin-secret:restart");
        independentProvider.CreateProtector(DataProtectionSystemSecretStore.Purpose).Unprotect(storedValue).Should().Be("pat-value");
    }

    /// <summary>
    /// Secrets written with the implicit configuration of earlier versions are re-protected at startup;
    /// secrets readable with neither key ring are reported as unreadable instead of failing.
    /// </summary>
    [Fact]
    public async Task Startup_MigratesSecretsFromLegacyKeyRing()
    {
        var databasePath = Path.Combine(_root, "legacy.db");
        var legacyKeyRing = Path.Combine(_root, "legacy-keys");
        string contentRoot;
        await using (var setup = new KeyRingWebApplicationFactory(databasePath, []))
        {
            contentRoot = setup.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
            var legacyValue = ProtectLikeLegacyHost(contentRoot, legacyKeyRing, "legacy-pat");
            await WithDbAsync(setup, async db =>
            {
                db.AppSettings.Add(new AppSetting { Key = "plugin-secret:legacy", Value = legacyValue });
                db.AppSettings.Add(new AppSetting { Key = "plugin-secret:lost", Value = ProtectLikeLegacyHost(contentRoot, Path.Combine(_root, "lost-keys"), "lost-pat") });
                await db.SaveChangesAsync();
            });
        }

        await using var upgraded = new KeyRingWebApplicationFactory(databasePath, new() { ["DataProtection:LegacyKeyRingPath"] = legacyKeyRing });
        string? migrated = null;
        string? lost = "unset";
        await WithSecretStoreAsync(upgraded, async store =>
        {
            migrated = await store.GetAsync("legacy");
            lost = await store.GetAsync("lost");
        });

        migrated.Should().Be("legacy-pat");
        lost.Should().BeNull();
        var currentProtector = upgraded.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(DataProtectionSystemSecretStore.Purpose);
        currentProtector.Unprotect(await ReadSettingAsync(upgraded, "plugin-secret:legacy")).Should().Be("legacy-pat");

        PluginSecretMigrationResult? rerun = null;
        await WithScopeAsync(upgraded, async services => rerun = await services.GetRequiredService<PluginSecretKeyRingMigration>().MigrateAsync());
        rerun.Should().Be(new PluginSecretMigrationResult(0, 1));
    }

    private DataProtectionKeyRing CreateKeyRing(DataProtectionKeyRingOptions options)
        => new(Options.Create(options), new TestHostEnvironment(_root));

    private static string ProtectLikeLegacyHost(string contentRoot, string keyRingPath, string secret)
    {
        // Reproduces the Data Protection setup of earlier versions: a real web host with the default
        // application discriminator (derived from the content root) and no explicit application name.
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = contentRoot, EnvironmentName = "Production" });
        builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyRingPath));
        using var app = builder.Build();
        return app.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(DataProtectionSystemSecretStore.Purpose)
            .Protect(secret);
    }

    private static Task WithSecretStoreAsync(SqliteFileWebApplicationFactory factory, Func<ISystemSecretStore, Task> action)
        => WithScopeAsync(factory, services => action(services.GetRequiredService<ISystemSecretStore>()));

    private static Task WithDbAsync(SqliteFileWebApplicationFactory factory, Func<RezepteDbContext, Task> action)
        => WithScopeAsync(factory, services => action(services.GetRequiredService<RezepteDbContext>()));

    private static async Task<string> ReadSettingAsync(SqliteFileWebApplicationFactory factory, string key)
    {
        var value = string.Empty;
        await WithDbAsync(factory, async db => value = (await db.AppSettings.FindAsync(key))!.Value);
        return value;
    }

    private static async Task WithScopeAsync(SqliteFileWebApplicationFactory factory, Func<IServiceProvider, Task> action)
    {
        using var scope = factory.Services.CreateScope();
        await action(scope.ServiceProvider);
    }

    private sealed class KeyRingWebApplicationFactory(string databasePath, Dictionary<string, string?> settings)
        : SqliteFileWebApplicationFactory(databasePath)
    {
        protected override bool DeleteFilesOnDispose => false;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        }
    }

    private sealed class TestHostEnvironment(string contentRoot) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = Path.Combine(contentRoot, "wwwroot");

        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();

        public string EnvironmentName { get; set; } = Environments.Production;

        public string ApplicationName { get; set; } = "Rezepte.Web";

        public string ContentRootPath { get; set; } = contentRoot;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
