using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Rezepte.Web.Health;

namespace Rezepte.Web.Extensions;

/// <summary>
/// Registers and maps the anonymous liveness and readiness endpoints.
/// </summary>
public static class HealthCheckExtensions
{
    /// <summary>
    /// Liveness endpoint path; answers without running any dependency check.
    /// </summary>
    public const string LivePath = "/health/live";

    /// <summary>
    /// Readiness endpoint path; runs all checks tagged with <see cref="ReadyTag"/>.
    /// </summary>
    public const string ReadyPath = "/health/ready";

    /// <summary>
    /// Tag of the checks that take part in the readiness endpoint.
    /// </summary>
    public const string ReadyTag = "ready";

    /// <summary>
    /// Upper bound for each readiness check; a check exceeding it reports unhealthy.
    /// </summary>
    public static readonly TimeSpan ReadinessCheckTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Adds the database and plugin readiness checks.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddRezepteHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: [ReadyTag], timeout: ReadinessCheckTimeout)
            .AddCheck<PluginHealthCheck>("plugins", tags: [ReadyTag], timeout: ReadinessCheckTimeout);
        return services;
    }

    /// <summary>
    /// Maps <see cref="LivePath"/> and <see cref="ReadyPath"/> as anonymous GET/HEAD endpoints.
    /// The response body only contains the aggregated status (<c>Healthy</c>, <c>Degraded</c> or <c>Unhealthy</c>);
    /// <c>Unhealthy</c> answers with HTTP 503.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The endpoint route builder.</returns>
    public static IEndpointRouteBuilder MapRezepteHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        Map(endpoints, LivePath, new HealthCheckOptions { Predicate = _ => false });
        Map(endpoints, ReadyPath, new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });
        return endpoints;
    }

    private static void Map(IEndpointRouteBuilder endpoints, string path, HealthCheckOptions options)
    {
        endpoints.MapHealthChecks(path, options)
            .WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head]))
            .AllowAnonymous();
    }
}
