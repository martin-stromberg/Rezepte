using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.Extensions.Options;
using Rezepte.Web.Configuration;

namespace Rezepte.Web.Security;

/// <summary>
/// Revalidates the user of interactive Blazor Server circuits periodically, so circuits lose their
/// authentication when the user is deleted, loses the admin role or changes the password.
/// </summary>
/// <param name="loggerFactory">Logger factory.</param>
/// <param name="validator">Session validator.</param>
/// <param name="options">Revalidation interval.</param>
public sealed class UserSessionRevalidatingAuthenticationStateProvider(
    ILoggerFactory loggerFactory,
    IUserSessionValidator validator,
    IOptions<AuthCookieOptions> options) : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    private readonly IUserSessionValidator _validator = validator;

    /// <inheritdoc />
    protected override TimeSpan RevalidationInterval { get; } = options.Value.ValidationInterval;

    /// <inheritdoc />
    protected override Task<bool> ValidateAuthenticationStateAsync(AuthenticationState authenticationState, CancellationToken cancellationToken) =>
        _validator.ValidateAsync(authenticationState.User, cancellationToken);
}
