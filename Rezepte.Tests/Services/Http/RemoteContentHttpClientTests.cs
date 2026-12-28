using System.Net;
using FluentAssertions;
using Rezepte.Web.Security;
using Rezepte.Web.Services.Http;
using Xunit;

namespace Rezepte.Tests.Services.Http;

/// <summary>
/// Tests for the primary handler of the remote content client.
/// </summary>
public class RemoteContentHttpClientTests
{
    /// <summary>
    /// The handler never follows redirects or uses a proxy on its own.
    /// </summary>
    [Fact]
    public void CreateHandler_ShouldDisableAutomaticRedirectsAndProxy()
    {
        using var handler = RemoteContentHttpClient.CreateHandler();

        handler.AllowAutoRedirect.Should().BeFalse();
        handler.UseProxy.Should().BeFalse();
        handler.ConnectCallback.Should().NotBeNull();
    }

    /// <summary>
    /// Requests to internal address literals are blocked when the connection is opened.
    /// </summary>
    /// <param name="url">Requested URL.</param>
    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("http://[::1]/")]
    public async Task Request_ShouldBlockInternalAddressLiteral(string url)
    {
        // Asserts no DNS lookup happens for an address that must already be blocked before one.
        using var client = new HttpClient(RemoteContentHttpClient.CreateHandler((_, _) => throw new InvalidOperationException("No DNS lookup expected."))); // stub-check: intentional

        var act = () => client.GetAsync(url);

        var ex = await act.Should().ThrowAsync<HttpRequestException>();
        FindBlocked(ex.Which).Should().NotBeNull();
    }

    /// <summary>
    /// A host name that resolves to an internal address at connection time is blocked (DNS rebinding).
    /// </summary>
    [Fact]
    public async Task Request_ShouldBlockHostResolvingToInternalAddress()
    {
        var resolved = new List<string>();
        using var client = new HttpClient(RemoteContentHttpClient.CreateHandler((host, _) =>
        {
            resolved.Add(host);
            return Task.FromResult(new[] { IPAddress.Parse("93.184.216.34"), IPAddress.Parse("10.0.0.5") });
        }));

        var act = () => client.GetAsync("http://rebind.example/recipe");

        var ex = await act.Should().ThrowAsync<HttpRequestException>();
        FindBlocked(ex.Which)!.Host.Should().Be("rebind.example");
        resolved.Should().Equal("rebind.example");
    }

    private static BlockedRemoteAddressException? FindBlocked(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is BlockedRemoteAddressException blocked)
            {
                return blocked;
            }
        }

        return null;
    }
}
