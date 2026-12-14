using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Rezepte.Web.Data;
using Rezepte.Web.Extensions;

namespace Rezepte.Web.Health;

/// <summary>
/// Readiness check that verifies the SQLite database can be opened and queried.
/// </summary>
/// <param name="db">The application database context.</param>
public sealed class DatabaseHealthCheck(RezepteDbContext db) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // SQLite busy waits are synchronous and ignore the cancellation token; bound them explicitly.
        db.Database.SetCommandTimeout(HealthCheckExtensions.ReadinessCheckTimeout);
        try
        {
            await db.AppSettings.AsNoTracking().AnyAsync(cancellationToken).ConfigureAwait(false);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("Database is not reachable.", ex);
        }
    }
}
