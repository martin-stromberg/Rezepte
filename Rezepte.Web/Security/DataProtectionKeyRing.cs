using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Rezepte.Web.Configuration;

namespace Rezepte.Web.Security;

/// <summary>
/// Resolves, prepares and validates the persistent Data Protection key ring directory.
/// </summary>
public sealed class DataProtectionKeyRing
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode GroupOrOtherAccess =
        UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
        UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;

    private readonly DataProtectionKeyRingOptions _options;
    private readonly IHostEnvironment _environment;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataProtectionKeyRing"/> class.
    /// </summary>
    /// <param name="options">The key ring options.</param>
    /// <param name="environment">The host environment providing the content root.</param>
    public DataProtectionKeyRing(IOptions<DataProtectionKeyRingOptions> options, IHostEnvironment environment)
    {
        _options = options.Value;
        _environment = environment;
        DirectoryPath = ResolvePath(_options.KeyRingPath ?? DataProtectionKeyRingOptions.DefaultKeyRingPath, "DataProtection:KeyRingPath");
        LegacyDirectoryPath = _options.LegacyKeyRingPath is null
            ? null
            : ResolvePath(_options.LegacyKeyRingPath, "DataProtection:LegacyKeyRingPath");

        if (environment is IWebHostEnvironment { WebRootPath: { Length: > 0 } webRoot } && IsSameOrBelow(DirectoryPath, webRoot))
        {
            throw new InvalidOperationException(
                $"DataProtection:KeyRingPath '{DirectoryPath}' must not be inside the web root '{webRoot}', where static files are served.");
        }
    }

    /// <summary>
    /// Absolute path of the key ring directory.
    /// </summary>
    public string DirectoryPath { get; }

    /// <summary>
    /// Absolute path of the legacy key ring directory, or <c>null</c> for the platform default location.
    /// </summary>
    public string? LegacyDirectoryPath { get; }

    /// <summary>
    /// Creates the key ring directory (owner-only on Unix) when missing and verifies that it is writable and that
    /// existing key files are readable.
    /// </summary>
    /// <param name="logger">The logger used for the startup diagnostics.</param>
    /// <exception cref="InvalidOperationException">The directory cannot be created or written, or a key file cannot be read.</exception>
    public void EnsureWritable(ILogger logger)
    {
        try
        {
            if (!Directory.Exists(DirectoryPath))
            {
                if (OperatingSystem.IsWindows())
                {
                    Directory.CreateDirectory(DirectoryPath);
                }
                else
                {
                    Directory.CreateDirectory(DirectoryPath, OwnerOnly);
                }
            }

            var probePath = Path.Combine(DirectoryPath, $".write-test-{Guid.NewGuid():N}");
            File.WriteAllBytes(probePath, []);
            File.Delete(probePath);

            foreach (var keyFile in Directory.EnumerateFiles(DirectoryPath, "*.xml"))
            {
                using var _ = File.OpenRead(keyFile);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException(
                $"The Data Protection key ring directory '{DirectoryPath}' (DataProtection:KeyRingPath) cannot be created, is not writable or contains unreadable key files: {ex.Message}",
                ex);
        }

        if (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(DirectoryPath) & GroupOrOtherAccess) != 0)
        {
            logger.LogWarning(
                "The Data Protection key ring directory {KeyRingPath} is accessible by group or others; restrict it to the service account (chmod 700).",
                DirectoryPath);
        }

        logger.LogInformation("Data Protection key ring: {KeyRingPath}", DirectoryPath);
    }

    /// <summary>
    /// Creates a read-only provider for data protected by versions before the explicit configuration: implicit
    /// application name derived from the content root and the legacy key ring location. Never generates keys.
    /// </summary>
    /// <returns>The legacy provider; the caller owns and disposes the returned service provider.</returns>
    public (IDataProtectionProvider Provider, IDisposable Lifetime) CreateLegacyProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_environment);
        var builder = services.AddDataProtection().DisableAutomaticKeyGeneration();
        if (LegacyDirectoryPath is not null)
        {
            builder.PersistKeysToFileSystem(new DirectoryInfo(LegacyDirectoryPath));
        }

        var serviceProvider = services.BuildServiceProvider();
        return (serviceProvider.GetRequiredService<IDataProtectionProvider>(), serviceProvider);
    }

    private static bool IsSameOrBelow(string path, string root)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var relative = Path.GetRelativePath(Path.GetFullPath(root), path);
        return !Path.IsPathRooted(relative)
            && !relative.Equals("..", comparison)
            && !relative.StartsWith(".." + Path.DirectorySeparatorChar, comparison);
    }

    private string ResolvePath(string configuredPath, string settingName)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException($"{settingName} must not be empty.");
        }

        try
        {
            var contentRoot = _environment.ContentRootPath ?? AppContext.BaseDirectory;
            return Path.GetFullPath(configuredPath, contentRoot);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new InvalidOperationException($"{settingName} '{configuredPath}' is not a valid path.", ex);
        }
    }
}
