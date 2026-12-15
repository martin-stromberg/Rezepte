using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Rezepte.Web.Data;
using Rezepte.Web.Security;

namespace Rezepte.Web.Services.Import.Plugins;

/// <summary>
/// Result of <see cref="PluginSecretKeyRingMigration.MigrateAsync"/>.
/// </summary>
/// <param name="Migrated">Secrets re-protected from the legacy key ring.</param>
/// <param name="Unreadable">Secrets readable with neither key ring; their PATs must be entered again.</param>
public sealed record PluginSecretMigrationResult(int Migrated, int Unreadable);

/// <summary>
/// Re-protects plugin source secrets written with the implicit Data Protection configuration of earlier versions
/// so that they remain readable with the explicit application name and key ring.
/// </summary>
/// <param name="db">The database context.</param>
/// <param name="dataProtectionProvider">The current Data Protection provider.</param>
/// <param name="keyRing">The key ring providing the legacy provider.</param>
/// <param name="logger">The logger.</param>
public sealed class PluginSecretKeyRingMigration(
    RezepteDbContext db,
    IDataProtectionProvider dataProtectionProvider,
    DataProtectionKeyRing keyRing,
    ILogger<PluginSecretKeyRingMigration> logger)
{
    /// <summary>
    /// Migrates all stored plugin secrets that the current key ring cannot read.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The migration counts.</returns>
    public async Task<PluginSecretMigrationResult> MigrateAsync(CancellationToken ct = default)
    {
        var settings = await db.AppSettings
            .Where(setting => setting.Key.StartsWith(DataProtectionSystemSecretStore.Prefix))
            .ToListAsync(ct)
            .ConfigureAwait(false);
        if (settings.Count == 0)
        {
            return new PluginSecretMigrationResult(0, 0);
        }

        var protector = dataProtectionProvider.CreateProtector(DataProtectionSystemSecretStore.Purpose);
        (IDataProtectionProvider Provider, IDisposable Lifetime)? legacy = null;
        var migrated = 0;
        var unreadable = new List<string>();

        try
        {
            foreach (var setting in settings)
            {
                if (CanUnprotect(protector, setting.Value))
                {
                    continue;
                }

                legacy ??= keyRing.CreateLegacyProvider();
                var legacyProtector = legacy.Value.Provider.CreateProtector(DataProtectionSystemSecretStore.Purpose);
                try
                {
                    setting.Value = protector.Protect(legacyProtector.Unprotect(setting.Value));
                    migrated++;
                }
                catch (Exception ex) when (ex is CryptographicException or InvalidOperationException)
                {
                    unreadable.Add(setting.Key[DataProtectionSystemSecretStore.Prefix.Length..]);
                }
            }
        }
        finally
        {
            legacy?.Lifetime.Dispose();
        }

        if (migrated > 0)
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            logger.LogInformation("Re-protected {Count} plugin source secret(s) with the Data Protection key ring {KeyRingPath}.", migrated, keyRing.DirectoryPath);
        }

        if (unreadable.Count > 0)
        {
            logger.LogWarning(
                "{Count} plugin source secret(s) cannot be decrypted with the current or the legacy Data Protection key ring and must be entered again: {SecretNames}",
                unreadable.Count,
                string.Join(", ", unreadable));
        }

        return new PluginSecretMigrationResult(migrated, unreadable.Count);
    }

    private static bool CanUnprotect(IDataProtector protector, string value)
    {
        try
        {
            protector.Unprotect(value);
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
