using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Rezepte.Web.Configuration;
using Rezepte.Web.Data;
using Rezepte.Web.Services;

namespace Rezepte.Web.Security;

/// <summary>
/// Checks whether an authenticated principal still matches the current state of its user.
/// </summary>
public interface IUserSessionValidator
{
    /// <summary>
    /// Returns <c>true</c> when the user of <paramref name="principal"/> still exists, the security version
    /// of the session matches and the admin role claim matches the stored admin flag.
    /// </summary>
    /// <param name="principal">Authenticated principal from the cookie or a Blazor circuit.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Whether the session is still valid.</returns>
    Task<bool> ValidateAsync(ClaimsPrincipal principal, CancellationToken ct = default);

    /// <summary>
    /// Drops the cached session state and the cached API token of a user, so the next request is validated
    /// against the database.
    /// </summary>
    /// <param name="userId">User id.</param>
    void Invalidate(string userId);
}

/// <summary>
/// Validates sessions against the database and caches the result for <see cref="AuthCookieOptions.ValidationInterval"/>.
/// </summary>
/// <param name="scopeFactory">Creates scopes for database access.</param>
/// <param name="cache">Cache for session states.</param>
/// <param name="tokens">Token service whose cached tokens are dropped on invalidation.</param>
/// <param name="options">Validation interval.</param>
public sealed class UserSessionValidator(
    IServiceScopeFactory scopeFactory,
    IMemoryCache cache,
    ITokenService tokens,
    IOptions<AuthCookieOptions> options) : IUserSessionValidator
{
    /// <summary>
    /// Claim type that carries the security version of the user at sign-in.
    /// </summary>
    public const string SecurityVersionClaimType = "rezepte:security_version";

    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IMemoryCache _cache = cache;
    private readonly ITokenService _tokens = tokens;
    private readonly TimeSpan _validationInterval = options.Value.ValidationInterval;
    private long _invalidationGeneration;

    /// <summary>
    /// Creates the claim that records the security version of a user.
    /// </summary>
    /// <param name="securityVersion">Current security version of the user.</param>
    /// <returns>The claim.</returns>
    public static Claim CreateSecurityVersionClaim(int securityVersion) =>
        new(SecurityVersionClaimType, securityVersion.ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer32);

    /// <inheritdoc />
    public async Task<bool> ValidateAsync(ClaimsPrincipal principal, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        // Sessions issued before security versions existed carry no claim and correspond to version 0.
        var versionClaim = principal.FindFirstValue(SecurityVersionClaimType);
        var sessionVersion = 0;
        if (versionClaim is not null && !int.TryParse(versionClaim, NumberStyles.None, CultureInfo.InvariantCulture, out sessionVersion))
        {
            return false;
        }

        var state = await GetStateAsync(userId, ct).ConfigureAwait(false);
        return state is not null
            && state.SecurityVersion == sessionVersion
            && state.IsAdmin == principal.IsInRole("Admin");
    }

    /// <inheritdoc />
    public void Invalidate(string userId)
    {
        ArgumentException.ThrowIfNullOrEmpty(userId);
        Interlocked.Increment(ref _invalidationGeneration);
        _cache.Remove(CacheKey(userId));
        _tokens.RemoveToken(userId);
    }

    private async Task<SessionState?> GetStateAsync(string userId, CancellationToken ct)
    {
        if (_cache.TryGetValue<SessionState?>(CacheKey(userId), out var cached))
        {
            return cached;
        }

        // A state read while an invalidation runs may be outdated and must not be cached.
        var generation = Interlocked.Read(ref _invalidationGeneration);
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        var state = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new SessionState(u.SecurityVersion, u.IsAdmin))
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        if (Interlocked.Read(ref _invalidationGeneration) == generation)
        {
            _cache.Set(CacheKey(userId), state, _validationInterval);
        }

        return state;
    }

    private static string CacheKey(string userId) => $"session-state:{userId}";

    private sealed record SessionState(int SecurityVersion, bool IsAdmin);
}
