using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Rezepte.Web.Security;

namespace Rezepte.Web.Services;

/// <summary>
/// Represents the circuit auth handler class.
/// </summary>
public class CircuitAuthHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private readonly ITokenService _tokenService;
    private readonly IUserSessionValidator _sessionValidator;

    /// <summary>
    /// Initializes a new instance of the <see cref="CircuitAuthHandler"/> class.
    /// </summary>
    /// <param name="httpContextAccessor">The http context accessor parameter.</param>
    /// <param name="authenticationStateProvider">The authentication state provider parameter.</param>
    /// <param name="tokenService">The token service parameter.</param>
    /// <param name="sessionValidator">Checks the circuit user against the stored user before a new token is issued.</param>
    public CircuitAuthHandler(IHttpContextAccessor httpContextAccessor, AuthenticationStateProvider authenticationStateProvider, ITokenService tokenService, IUserSessionValidator sessionValidator)
    {
        _httpContextAccessor = httpContextAccessor;
        _authenticationStateProvider = authenticationStateProvider;
        _tokenService = tokenService;
        _sessionValidator = sessionValidator;
    }

    /// <summary>
    /// Sends the async.
    /// </summary>
    /// <param name="request">The request parameter.</param>
    /// <param name="cancellationToken">The cancellation token parameter.</param>
    /// <returns>The result.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            // BL0013 justified (issue #234): a DelegatingHandler lives outside the component
            // hierarchy and cannot receive a cascading AuthenticationState — the provider call
            // is the intended circuit fallback when HttpContext.User is not authenticated.
#pragma warning disable BL0013
            var authState = await _authenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
            user = authState.User;
        }

        if (user?.Identity?.IsAuthenticated == true)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                var username = user.Identity?.Name ?? user.FindFirstValue(ClaimTypes.Name) ?? userId;
                var isAdmin = user.IsInRole("Admin");

                // The token cache is shared by all sessions of a user; a revoked circuit must not use it.
                string? token = null;
                if (await _sessionValidator.ValidateAsync(user, cancellationToken))
                {
                    token = _tokenService.GetToken(userId);
                    if (string.IsNullOrEmpty(token))
                    {
                        token = _tokenService.CreateToken(userId, username, isAdmin);
                    }
                }

                if (!string.IsNullOrEmpty(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
