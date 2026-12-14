using System.Diagnostics;
using System.Diagnostics.Metrics;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Rezepte.Web.Extensions;
using Rezepte.Web.Telemetry;
using Xunit;

namespace Rezepte.Tests.Telemetry;

/// <summary>
/// Tests for the optional OpenTelemetry export (issue #273).
/// </summary>
public sealed class TelemetryTests
{
    /// <summary>
    /// Without any endpoint nothing is registered.
    /// </summary>
    [Fact]
    public void AddRezepteTelemetry_ShouldRegisterNothingWithoutEndpoint()
    {
        var services = new ServiceCollection();

        var enabled = services.AddRezepteTelemetry(Config());

        enabled.Should().BeFalse();
        services.Should().BeEmpty();
    }

    /// <summary>
    /// With the application key, tracing and metrics register the built-in ASP.NET Core server signals.
    /// </summary>
    /// <param name="key">The configuration key holding the endpoint.</param>
    [Theory]
    [InlineData(TelemetryExtensions.EndpointKey)]
    [InlineData(TelemetryExtensions.StandardEndpointKey)]
    public void AddRezepteTelemetry_ShouldRegisterServerTracesAndMetrics(string key)
    {
        var configuration = Config((key, "http://127.0.0.1:4317"));
        var services = new ServiceCollection().AddLogging().AddSingleton<IConfiguration>(configuration);

        services.AddRezepteTelemetry(configuration).Should().BeTrue();

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<TracerProvider>().Should().NotBeNull();
        provider.GetRequiredService<MeterProvider>().Should().NotBeNull();

        using var source = new ActivitySource("Microsoft.AspNetCore");
        source.HasListeners().Should().BeTrue();
        foreach (var meterName in TelemetryExtensions.Meters)
        {
            using var meter = new Meter(meterName);
            meter.CreateCounter<long>($"probe.{Guid.NewGuid():N}").Enabled.Should().BeTrue(meterName);
        }
    }

    /// <summary>
    /// Invalid endpoints and protocols fail at startup.
    /// </summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="protocol">The protocol.</param>
    [Theory]
    [InlineData("collector:4317", null)]
    [InlineData("ftp://collector:4317", null)]
    [InlineData("http://collector:4317", "udp")]
    public void AddRezepteTelemetry_ShouldRejectInvalidConfiguration(string endpoint, string? protocol)
    {
        var configuration = Config((TelemetryExtensions.EndpointKey, endpoint), (TelemetryExtensions.ProtocolKey, protocol));

        var act = () => new ServiceCollection().AddRezepteTelemetry(configuration);

        act.Should().Throw<InvalidOperationException>().WithMessage("*OpenTelemetry:Otlp*");
    }

    /// <summary>
    /// The application endpoint is a base URL; http/protobuf gets the per-signal path appended.
    /// </summary>
    /// <param name="protocol">The protocol.</param>
    /// <param name="expected">The expected trace exporter endpoint.</param>
    [Theory]
    [InlineData(null, "http://collector:4317/")]
    [InlineData("grpc", "http://collector:4317/")]
    [InlineData("http/protobuf", "http://collector:4318/v1/traces")]
    public void Apply_ShouldDeriveSignalEndpoint(string? protocol, string expected)
    {
        var port = protocol == "http/protobuf" ? 4318 : 4317;
        var settings = TelemetryExtensions.OtlpSettings.Resolve(Config(
            (TelemetryExtensions.EndpointKey, $"http://collector:{port}/"),
            (TelemetryExtensions.ProtocolKey, protocol),
            (TelemetryExtensions.HeadersKey, "api-key=secret")))!;
        var options = new OtlpExporterOptions();

        settings.Apply(options, "v1/traces");

        options.Endpoint.Should().Be(new Uri(expected));
        options.Headers.Should().Be("api-key=secret");
    }

    /// <summary>
    /// The signal path is appended to the path of the base URL, keeping its query.
    /// </summary>
    [Theory]
    [InlineData("https://collector.example.test/otlp?tenant=a", "https://collector.example.test/otlp/v1/metrics?tenant=a")]
    [InlineData("https://:secret@collector.example.test/", "https://:secret@collector.example.test/v1/metrics")]
    [InlineData("https://user:secret@collector.example.test/otlp/", "https://user:secret@collector.example.test/otlp/v1/metrics")]
    public void Apply_ShouldAppendSignalPathToEndpointPath(string endpoint, string expected)
    {
        var settings = TelemetryExtensions.OtlpSettings.Resolve(Config(
            (TelemetryExtensions.EndpointKey, endpoint),
            (TelemetryExtensions.ProtocolKey, "http/protobuf")))!;
        var options = new OtlpExporterOptions();

        settings.Apply(options, "v1/metrics");

        options.Endpoint.Should().Be(new Uri(expected));
    }

    /// <summary>
    /// Share tokens and sensitive query values are removed from exported server spans.
    /// </summary>
    [Fact]
    public void RedactionProcessor_ShouldRemoveSecretsFromSpan()
    {
        using var activity = new Activity("Microsoft.AspNetCore.Hosting.HttpRequestIn");
        activity.SetTag("url.path", "/rezepte/share/abcdef123456");
        activity.SetTag("url.query", "token=secret-token&page=2");
        activity.SetTag("url.full", "https://example.test/api/share/abcdef123456?access_token=abc");
        activity.SetTag("http.route", "/share/{Token}");
        activity.DisplayName = "GET /share/{Token}";
        activity.SetTag("client.address", "203.0.113.7");
        activity.SetTag("network.peer.address", "127.0.0.1");
        activity.SetTag("network.peer.port", 41234);
        activity.SetTag("user_agent.original", "Mozilla/5.0");

        new TelemetryRedactionProcessor().OnEnd(activity);

        activity.TagObjects.Select(t => t.Key).Should().NotContain(["client.address", "network.peer.address", "network.peer.port", "user_agent.original"]);

        activity.GetTagItem("url.path").Should().Be("/rezepte/share/" + LogRedaction.RedactedValue);
        activity.GetTagItem("url.query").Should().Be($"token={LogRedaction.RedactedValue}&page=2");
        ((string)activity.GetTagItem("url.full")!).Should().NotContain("abcdef123456").And.NotContain("access_token=abc");
        activity.DisplayName.Should().Be("GET /share/{Token}");
    }

    /// <summary>
    /// Span names without a route template are redacted.
    /// </summary>
    [Fact]
    public void RedactionProcessor_ShouldRedactDisplayNameWithoutRoute()
    {
        using var activity = new Activity("Microsoft.AspNetCore.Hosting.HttpRequestIn");
        activity.DisplayName = "GET /share/abcdef123456";

        new TelemetryRedactionProcessor().OnEnd(activity);

        activity.DisplayName.Should().Be("GET /share/" + LogRedaction.RedactedValue);
    }

    /// <summary>
    /// Health-probe spans are not exported.
    /// </summary>
    /// <param name="route">The matched route.</param>
    [Theory]
    [InlineData(HealthCheckExtensions.LivePath)]
    [InlineData(HealthCheckExtensions.ReadyPath)]
    public void RedactionProcessor_ShouldDropHealthProbeSpans(string route)
    {
        using var activity = new Activity("Microsoft.AspNetCore.Hosting.HttpRequestIn");
        activity.ActivityTraceFlags = ActivityTraceFlags.Recorded;
        activity.SetTag("http.route", route);

        new TelemetryRedactionProcessor().OnEnd(activity);

        activity.Recorded.Should().BeFalse();
    }

    private static IConfiguration Config(params (string Key, string? Value)[] values)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)))
            .Build();
}
