using Microsoft.EntityFrameworkCore;
using Rezepte.Web.Data;
using Rezepte.Web.Security;
using Rezepte.Web.Services.Import.Plugins;

namespace Rezepte.Web.Extensions;

/// <summary>
/// Represents the web application extensions class.
/// </summary>
public static class WebApplicationExtensions
{
    /// <summary>
    /// Applies the database migrations async.
    /// </summary>
    /// <param name="app">The app parameter.</param>
    public static async Task ApplyDatabaseMigrationsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var hasMigrations = db.Database.GetMigrations().Any();
        if (hasMigrations)
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }
    }

    /// <summary>
    /// Creates and validates the Data Protection key ring directory before the application serves requests.
    /// </summary>
    /// <param name="app">The app parameter.</param>
    public static void EnsureDataProtectionKeyRing(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DataProtectionKeyRing));
        app.Services.GetRequiredService<DataProtectionKeyRing>().EnsureWritable(logger);
    }

    /// <summary>
    /// Re-protects plugin source secrets written with the Data Protection configuration of earlier versions.
    /// </summary>
    /// <param name="app">The app parameter.</param>
    public static async Task MigratePluginSecretsToKeyRingAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<PluginSecretKeyRingMigration>().MigrateAsync();
    }
}
