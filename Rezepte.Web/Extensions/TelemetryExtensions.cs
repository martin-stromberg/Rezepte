using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Rezepte.Web.Telemetry;

namespace Rezepte.Web.Extensions;

/// <summary>
/// Optional OpenTelemetry tracing and metrics export via OTLP.
/// Nothing is registered unless an OTLP endpoint is configured.
/// </summary>
public static class TelemetryExtensions
{
    /// <summary>
    /// Service name reported as the <c>service.name</c> resource attribute.
    /// </summary>
    public const string ServiceName = "Rezepte";

    /// <summary>
    /// Application-specific OTLP endpoint key (base URL of the collector).
    /// </summary>
    public const string EndpointKey = "OpenTelemetry:Otlp:Endpoint";

    /// <summary>
    /// Application-specific OTLP protocol key (<c>grpc</c> or <c>http/protobuf</c>).
    /// </summary>
    public const string ProtocolKey = "OpenTelemetry:Otlp:Protocol";

    /// <summary>
    /// Application-specific OTLP headers key (<c>key1=value1,key2=value2</c>).
    /// </summary>
    public const string HeadersKey = "OpenTelemetry:Otlp:Headers";

    /// <summary>
    /// Standard OpenTelemetry environment variable used when <see cref="EndpointKey"/> is not set.
    /// </summary>
    public const string StandardEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    /// <summary>
    /// Activity sources exported as traces (built-in ASP.NET Core HTTP server spans).
    /// </summary>
    public static readonly IReadOnlyList<string> TraceSources = ["Microsoft.AspNetCore"];

    /// <summary>
    /// Meters exported as metrics (HTTP server and Kestrel connection metrics).
    /// </summary>
    public static readonly IReadOnlyList<string> Meters = ["Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Server.Kestrel"];

    /// <summary>
    /// Registers OpenTelemetry tracing and metrics with an OTLP exporter when an endpoint is configured.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns><c>true</c> when telemetry export was registered; otherwise <c>false</c>.</returns>
    /// <exception cref="InvalidOperationException">The endpoint or protocol is invalid.</exception>
    public static bool AddRezepteTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = OtlpSettings.Resolve(configuration);
        if (settings is null)
        {
            return false;
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(ServiceName, serviceVersion: ApplicationVersion.Current))
            .WithTracing(tracing => tracing
                .AddSource([.. TraceSources])
                .AddProcessor(new TelemetryRedactionProcessor())
                .AddOtlpExporter(options => settings.Apply(options, "v1/traces")))
            .WithMetrics(metrics => metrics
                .AddMeter([.. Meters])
                .AddOtlpExporter(options => settings.Apply(options, "v1/metrics")));
        return true;
    }

    internal sealed record OtlpSettings(Uri? ApplicationEndpoint, OtlpExportProtocol? Protocol, string? Headers)
    {
        public static OtlpSettings? Resolve(IConfiguration configuration)
        {
            var applicationEndpoint = configuration[EndpointKey];
            var standardEndpoint = configuration[StandardEndpointKey];
            var useApplicationKey = !string.IsNullOrWhiteSpace(applicationEndpoint);
            var raw = useApplicationKey ? applicationEndpoint : standardEndpoint;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var key = useApplicationKey ? EndpointKey : StandardEndpointKey;
            if (!Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var endpoint) ||
                (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException($"The OTLP endpoint configured in '{key}' must be an absolute http or https URI.");
            }

            var headers = configuration[HeadersKey];
            return new OtlpSettings(
                useApplicationKey ? endpoint : null,
                ParseProtocol(configuration[ProtocolKey]),
                string.IsNullOrWhiteSpace(headers) ? null : headers);
        }

        public void Apply(OtlpExporterOptions options, string signalPath)
        {
            if (Protocol is { } protocol)
            {
                options.Protocol = protocol;
            }

            if (Headers is not null)
            {
                options.Headers = Headers;
            }

            // Endpoints from OTEL_EXPORTER_OTLP_ENDPOINT are handled by the exporter itself,
            // which appends the signal path for http/protobuf. A programmatic endpoint is used
            // verbatim, so the signal path is appended here to keep both keys equivalent.
            if (ApplicationEndpoint is not null)
            {
                if (options.Protocol == OtlpExportProtocol.HttpProtobuf)
                {
                    var builder = new UriBuilder(ApplicationEndpoint);
                    builder.Path = builder.Path.TrimEnd('/') + "/" + signalPath;
                    options.Endpoint = builder.Uri;
                }
                else
                {
                    options.Endpoint = ApplicationEndpoint;
                }
            }
        }

        private static OtlpExportProtocol? ParseProtocol(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Trim().ToLowerInvariant() switch
            {
                "grpc" => OtlpExportProtocol.Grpc,
                "http/protobuf" => OtlpExportProtocol.HttpProtobuf,
                _ => throw new InvalidOperationException($"The OTLP protocol configured in '{ProtocolKey}' must be 'grpc' or 'http/protobuf'."),
            };
        }
    }
}
