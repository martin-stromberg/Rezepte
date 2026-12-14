using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Rezepte.Web.Data;
using Rezepte.Web.Extensions;
using Rezepte.Web.Services.Import.Plugins;

namespace Rezepte.Web.Health;

/// <summary>
/// Readiness check for the import plugin state persisted by the plugin manager.
/// </summary>
/// <remarks>
/// A plugin with <see cref="PluginStatus.IntegrityFailed"/> makes the application not ready,
/// regardless of whether it is enabled, because it indicates a possibly tampered artifact.
/// Enabled plugins in any other non-loaded state report <see cref="HealthStatus.Degraded"/>:
/// recipes stay usable, only the affected import is unavailable.
/// </remarks>
/// <param name="db">The application database context.</param>
public sealed class PluginHealthCheck(RezepteDbContext db) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // SQLite busy waits are synchronous and ignore the cancellation token; bound them explicitly.
        db.Database.SetCommandTimeout(HealthCheckExtensions.ReadinessCheckTimeout);
        var statuses = await db.PluginSettings
            .AsNoTracking()
            .Where(p => p.Status == PluginStatus.IntegrityFailed || (p.Enabled && p.Status != PluginStatus.Loaded))
            .Select(p => p.Status)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (statuses.Contains(PluginStatus.IntegrityFailed))
        {
            return HealthCheckResult.Unhealthy("Plugin integrity verification failed.");
        }

        return statuses.Count > 0
            ? HealthCheckResult.Degraded("Enabled plugins are not loaded.")
            : HealthCheckResult.Healthy();
    }
}
