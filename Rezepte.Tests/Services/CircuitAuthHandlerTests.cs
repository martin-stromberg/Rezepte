using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Moq;
using Rezepte.Web.Security;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Services;

/// <summary>
/// Class representing the circuit auth handler tests.
/// </summary>
public class CircuitAuthHandlerTests
{
    private static ClaimsPrincipal AuthenticatedUser(string userId, string username, bool isAdmin = false)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, username)
        };
        if (isAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    private static CircuitAuthHandler CreateHandler(
        IHttpContextAccessor? httpContextAccessor = null,
        AuthenticationStateProvider? authProvider = null,
        ITokenService? tokenService = null,
        HttpMessageHandler? inner = null,
        bool sessionValid = true)
    {
        var sessionValidator = new Mock<IUserSessionValidator>();
        sessionValidator.Setup(v => v.ValidateAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>())).ReturnsAsync(sessionValid);
        var handler = new CircuitAuthHandler(
            httpContextAccessor ?? new HttpContextAccessor(),
            authProvider ?? new FakeAuthStateProvider(new AuthenticationState(new ClaimsPrincipal())),
            tokenService ?? Mock.Of<ITokenService>(),
            sessionValidator.Object);
        handler.InnerHandler = inner ?? new TestHandler();
        return handler;
    }

    /// <summary>
    /// Sets authorization header from http context.
    /// </summary>
    [Fact]
    public async Task Sets_authorization_header_from_http_context()
    {
        var user = AuthenticatedUser("u1", "Max");
        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = user }
        };

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(s => s.GetToken("u1")).Returns("cached-token");

        var handler = CreateHandler(httpContextAccessor, tokenService: tokenService.Object);
        var client = new HttpClient(handler);

        var response = await client.GetAsync("http://localhost/api/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var captured = ((TestHandler)handler.InnerHandler!).LastRequest;
        captured!.Headers.Authorization.Should().Be(new AuthenticationHeaderValue("Bearer", "cached-token"));
    }

    /// <summary>
    /// Falls back to authentication state provider when http context is null.
    /// </summary>
    [Fact]
    public async Task Falls_back_to_authentication_state_provider_when_http_context_is_null()
    {
        var user = AuthenticatedUser("u2", "Maria");
        var authProvider = new FakeAuthStateProvider(new AuthenticationState(user));

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(s => s.GetToken("u2")).Returns<string?>(_ => null);
        tokenService.Setup(s => s.CreateToken("u2", "Maria", false)).Returns("new-token");

        var handler = CreateHandler(authProvider: authProvider, tokenService: tokenService.Object);
        var client = new HttpClient(handler);

        var response = await client.GetAsync("http://localhost/api/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var captured = ((TestHandler)handler.InnerHandler!).LastRequest;
        captured!.Headers.Authorization.Should().Be(new AuthenticationHeaderValue("Bearer", "new-token"));
    }

    /// <summary>
    /// Does not set authorization for anonymous user.
    /// </summary>
    [Fact]
    public async Task Does_not_set_authorization_for_anonymous_user()
    {
        var handler = CreateHandler();
        var client = new HttpClient(handler);

        var response = await client.GetAsync("http://localhost/api/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var captured = ((TestHandler)handler.InnerHandler!).LastRequest;
        captured!.Headers.Authorization.Should().BeNull();
    }

    /// <summary>
    /// Caches new token for authenticated user.
    /// </summary>
    [Fact]
    public async Task Caches_new_token_for_authenticated_user()
    {
        var user = AuthenticatedUser("u3", "Anna");
        var authProvider = new FakeAuthStateProvider(new AuthenticationState(user));

        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(s => s.GetToken("u3")).Returns<string?>(_ => null);
        tokenService.Setup(s => s.CreateToken("u3", "Anna", false)).Returns("created");

        var handler = CreateHandler(authProvider: authProvider, tokenService: tokenService.Object);
        var client = new HttpClient(handler);

        await client.GetAsync("http://localhost/api/users/me");

        tokenService.Verify(s => s.CreateToken("u3", "Anna", false), Times.Once);
    }

    private class FakeAuthStateProvider : AuthenticationStateProvider
    {
        private readonly AuthenticationState _state;

        public FakeAuthStateProvider(AuthenticationState state)
        {
            _state = state;
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync()
            => Task.FromResult(_state);
    }

    private class TestHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    /// <summary>
    /// No new token is issued for a circuit whose user state is outdated (e.g. admin role removed).
    /// </summary>
    [Fact]
    public async Task Does_not_create_token_when_session_is_invalid()
    {
        var user = AuthenticatedUser("u4", "Ben", isAdmin: true);
        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
        var tokenService = new Mock<ITokenService>();
        var inner = new TestHandler();
        var handler = CreateHandler(httpContextAccessor, tokenService: tokenService.Object, inner: inner, sessionValid: false);
        using var invoker = new HttpMessageInvoker(handler);

        using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");
        await invoker.SendAsync(request, CancellationToken.None);

        request.Headers.Authorization.Should().BeNull();
        tokenService.Verify(s => s.CreateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
    }

    /// <summary>
    /// A revoked circuit does not reuse a token cached by another session of the same user.
    /// </summary>
    [Fact]
    public async Task Does_not_use_cached_token_when_session_is_invalid()
    {
        var user = AuthenticatedUser("u5", "Eva");
        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
        var tokenService = new Mock<ITokenService>();
        tokenService.Setup(s => s.GetToken("u5")).Returns("fresh-login-token");
        var handler = CreateHandler(httpContextAccessor, tokenService: tokenService.Object, sessionValid: false);
        using var invoker = new HttpMessageInvoker(handler);

        using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test");
        await invoker.SendAsync(request, CancellationToken.None);

        request.Headers.Authorization.Should().BeNull();
    }
}
