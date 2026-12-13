namespace Rezepte.Web.Configuration;

/// <summary>
/// Lifetime and revalidation settings of the website authentication cookie.
/// </summary>
public sealed class AuthCookieOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "AuthCookie";

    /// <summary>
    /// Lifetime of the authentication cookie. The lifetime slides while the user is active.
    /// </summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromDays(8);

    /// <summary>
    /// Maximum time a validated session state is cached before the user is checked against the database again.
    /// Changes made through the user service take effect immediately within the same process.
    /// </summary>
    public TimeSpan ValidationInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Returns <c>true</c> when both durations are positive.
    /// </summary>
    /// <returns>Whether the options are valid.</returns>
    public bool IsValid() => Lifetime > TimeSpan.Zero && ValidationInterval > TimeSpan.Zero;
}
