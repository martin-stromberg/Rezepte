using System.Net;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;
using Rezepte.Tests.TestSupport;
using Rezepte.Web.Data;
using Rezepte.Web.Entities;
using Rezepte.Web.Services.Import.Plugins;
using Xunit;

namespace Rezepte.Tests.Health;

/// <summary>
/// Integration tests for the anonymous liveness and readiness endpoints (issue #273).
/// </summary>
public sealed class HealthEndpointTests : IAsyncLifetime
{
    private readonly SqliteFileWebApplicationFactory _factory =
        new(Path.Combine(Path.GetTempPath(), $"rezepte-health-{Guid.NewGuid():N}.db"));

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    /// <summary>
    /// Both endpoints answer anonymously before the first user exists, without redirecting to registration.
    /// </summary>
    /// <param name="path">The endpoint path.</param>
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Endpoint_ShouldAnswerHealthyAnonymouslyWithoutUsers(string path)
    {
        var client = _factory.CreateAnonymousClient();

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Location.Should().BeNull();
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("Healthy");
    }

    /// <summary>
    /// The endpoints stay anonymous once users exist, without redirecting to login.
    /// </summary>
    [Fact]
    public async Task Endpoint_ShouldNotRedirectToLoginWhenUsersExist()
    {
        await WithDbAsync(db => db.Users.Add(new User { Username = "admin", Email = "admin@example.test", PasswordHash = "x", IsAdmin = true }));
        var client = _factory.CreateAnonymousClient();

        var root = await client.GetAsync("/", TestContext.Current.CancellationToken);
        var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        root.StatusCode.Should().Be(HttpStatusCode.Redirect, "the test must prove the login redirect is active");
        ready.StatusCode.Should().Be(HttpStatusCode.OK);
        ready.Headers.Location.Should().BeNull();
    }

    /// <summary>
    /// A database failure makes the application not ready, while liveness stays healthy.
    /// The response does not expose exception details.
    /// </summary>
    [Fact]
    public async Task Ready_ShouldReturn503WithoutDetailsWhenDatabaseFails()
    {
        var client = _factory.CreateAnonymousClient();
        await WithDbAsync(db => db.Database.ExecuteSqlRawAsync("DROP TABLE AppSettings"));

        var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        var live = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        ready.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await ready.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("Unhealthy");
        live.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    /// <summary>
    /// A plugin with failed integrity verification makes the application not ready, even when disabled.
    /// </summary>
    [Fact]
    public async Task Ready_ShouldReturn503WhenPluginIntegrityFailed()
    {
        var client = _factory.CreateAnonymousClient();
        await WithDbAsync(db => db.PluginSettings.Add(Plugin(PluginStatus.IntegrityFailed, enabled: false)));

        var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        ready.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await ready.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("Unhealthy");
    }

    /// <summary>
    /// Enabled plugins that failed to load degrade readiness without making the application unavailable;
    /// disabled failed plugins are ignored.
    /// </summary>
    /// <param name="status">The plugin status.</param>
    /// <param name="enabled">Whether the plugin is enabled.</param>
    /// <param name="expected">The expected response body.</param>
    [Theory]
    [InlineData(PluginStatus.LoadFailed, true, "Degraded")]
    [InlineData(PluginStatus.RuntimeFailed, true, "Degraded")]
    [InlineData(PluginStatus.Incompatible, true, "Degraded")]
    [InlineData(PluginStatus.Missing, true, "Degraded")]
    [InlineData(PluginStatus.LoadFailed, false, "Healthy")]
    public async Task Ready_ShouldReturn200ForNonCriticalPluginStates(string status, bool enabled, string expected)
    {
        var client = _factory.CreateAnonymousClient();
        await WithDbAsync(db => db.PluginSettings.Add(Plugin(status, enabled)));

        var ready = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        ready.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ready.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be(expected);
    }

    /// <summary>
    /// Health responses must not be cached by proxies.
    /// </summary>
    [Fact]
    public async Task Ready_ShouldDisableCaching()
    {
        var response = await _factory.CreateAnonymousClient().GetAsync("/health/ready", TestContext.Current.CancellationToken);

        response.Headers.CacheControl!.NoCache.Should().BeTrue();
        response.Headers.CacheControl.NoStore.Should().BeTrue();
    }

    /// <summary>
    /// Only GET and HEAD are mapped.
    /// </summary>
    [Fact]
    public async Task Ready_ShouldRejectPost()
    {
        var response = await _factory.CreateAnonymousClient().PostAsync("/health/ready", null, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
    }

    /// <summary>
    /// Without a configured OTLP endpoint no tracer provider (and thus no exporter) is registered.
    /// </summary>
    [Fact]
    public void Telemetry_ShouldNotBeRegisteredWithoutEndpoint()
    {
        _factory.Services.GetService<TracerProvider>().Should().BeNull();
    }

    private async Task WithDbAsync(Func<RezepteDbContext, object> action)
    {
        _ = _factory.Server;
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        if (action(db) is Task task)
        {
            await task;
        }

        await db.SaveChangesAsync();
    }

    private static PluginSetting Plugin(string status, bool enabled) => new()
    {
        PluginId = $"test.{Guid.NewGuid():N}",
        DisplayName = "Test",
        AssemblyName = "Test.Plugin",
        TypeName = "Test.Plugin.Type",
        Enabled = enabled,
        Status = status,
        Error = "/secret/path/plugin.dll could not be loaded",
    };
}

/// <summary>
/// Health endpoints behind the documented reverse-proxy sub-path (<c>PathBase=/rezepte</c>).
/// </summary>
public sealed class HealthEndpointPathBaseTests
{
    /// <summary>
    /// Both endpoints are reachable with the path-base prefix.
    /// </summary>
    /// <param name="path">The endpoint path.</param>
    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Endpoint_ShouldAnswerUnderPathBase(string path)
    {
        await using var factory = new PathBaseSqliteFileWebApplicationFactory(
            Path.Combine(Path.GetTempPath(), $"rezepte-health-pb-{Guid.NewGuid():N}.db"));

        var response = await factory.CreateAnonymousClient().GetAsync(
            PathBaseSqliteFileWebApplicationFactory.PathBase + path, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("Healthy");
    }
}
