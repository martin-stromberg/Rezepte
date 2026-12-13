using System.Security.Claims;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using Rezepte.Web.Configuration;
using Rezepte.Web.Data;
using Rezepte.Web.Security;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Security;

/// <summary>
/// Tests for <see cref="UserSessionValidator"/>.
/// </summary>
public sealed class UserSessionValidatorTests : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly Mock<ITokenService> _tokens = new();
    private readonly UserSessionValidator _sut;

    /// <summary>
    /// Creates a validator backed by an in-memory database.
    /// </summary>
    public UserSessionValidatorTests()
    {
        var databaseName = Guid.NewGuid().ToString();
        _services = new ServiceCollection()
            .AddDbContext<RezepteDbContext>(o => o.UseInMemoryDatabase(databaseName))
            .BuildServiceProvider();
        _sut = new UserSessionValidator(
            _services.GetRequiredService<IServiceScopeFactory>(),
            new MemoryCache(new MemoryCacheOptions()),
            _tokens.Object,
            Options.Create(new AuthCookieOptions { ValidationInterval = TimeSpan.FromHours(1) }));
    }

    /// <inheritdoc />
    public void Dispose() => _services.Dispose();

    /// <summary>
    /// A principal matching the stored user is valid.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ShouldAccept_WhenPrincipalMatchesUser()
    {
        await AddUserAsync("u1", isAdmin: true, securityVersion: 2);

        var valid = await _sut.ValidateAsync(CreatePrincipal("u1", isAdmin: true, securityVersion: 2));

        valid.Should().BeTrue();
    }

    /// <summary>
    /// Sessions issued before security versions existed are treated as version 0.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ShouldTreatMissingVersionClaimAsZero()
    {
        await AddUserAsync("u1", isAdmin: false, securityVersion: 0);

        var valid = await _sut.ValidateAsync(CreatePrincipal("u1", isAdmin: false, securityVersion: null));

        valid.Should().BeTrue();
    }

    /// <summary>
    /// Sessions of deleted users are rejected.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ShouldReject_WhenUserDoesNotExist()
    {
        var valid = await _sut.ValidateAsync(CreatePrincipal("missing", isAdmin: false, securityVersion: 0));

        valid.Should().BeFalse();
    }

    /// <summary>
    /// Sessions with an outdated security version are rejected.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ShouldReject_WhenSecurityVersionDiffers()
    {
        await AddUserAsync("u1", isAdmin: false, securityVersion: 1);

        var valid = await _sut.ValidateAsync(CreatePrincipal("u1", isAdmin: false, securityVersion: 0));

        valid.Should().BeFalse();
    }

    /// <summary>
    /// Sessions that still carry the admin role after it was revoked are rejected.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ShouldReject_WhenAdminRoleClaimIsStale()
    {
        await AddUserAsync("u1", isAdmin: false, securityVersion: 0);

        var valid = await _sut.ValidateAsync(CreatePrincipal("u1", isAdmin: true, securityVersion: 0));

        valid.Should().BeFalse();
    }

    /// <summary>
    /// Principals without user id or with a malformed version claim are rejected.
    /// </summary>
    [Fact]
    public async Task ValidateAsync_ShouldReject_InvalidClaims()
    {
        await AddUserAsync("u1", isAdmin: false, securityVersion: 0);
        var malformed = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "u1"), new Claim(UserSessionValidator.SecurityVersionClaimType, "x")], "test"));

        (await _sut.ValidateAsync(new ClaimsPrincipal(new ClaimsIdentity("test")))).Should().BeFalse();
        (await _sut.ValidateAsync(malformed)).Should().BeFalse();
    }

    /// <summary>
    /// The user state is cached until it is invalidated; invalidation also drops the cached API token.
    /// </summary>
    [Fact]
    public async Task Invalidate_ShouldDropCachedStateAndToken()
    {
        await AddUserAsync("u1", isAdmin: false, securityVersion: 0);
        var principal = CreatePrincipal("u1", isAdmin: false, securityVersion: 0);
        (await _sut.ValidateAsync(principal)).Should().BeTrue();

        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
            var user = await db.Users.SingleAsync(u => u.Id == "u1");
            user.SecurityVersion = 1;
            await db.SaveChangesAsync();
        }

        (await _sut.ValidateAsync(principal)).Should().BeTrue("the state is cached for the validation interval");

        _sut.Invalidate("u1");

        (await _sut.ValidateAsync(principal)).Should().BeFalse();
        _tokens.Verify(t => t.RemoveToken("u1"), Times.Once);
    }

    /// <summary>
    /// Durations must be positive; zero would break caching and circuit revalidation.
    /// </summary>
    /// <param name="lifetime">Cookie lifetime.</param>
    /// <param name="interval">Validation interval.</param>
    /// <param name="expected">Expected result.</param>
    [Theory]
    [InlineData("08:00:00", "00:01:00", true)]
    [InlineData("08:00:00", "00:00:00", false)]
    [InlineData("00:00:00", "00:01:00", false)]
    [InlineData("08:00:00", "-00:01:00", false)]
    public void AuthCookieOptions_IsValid_ShouldRequirePositiveDurations(string lifetime, string interval, bool expected)
    {
        new AuthCookieOptions { Lifetime = TimeSpan.Parse(lifetime), ValidationInterval = TimeSpan.Parse(interval) }
            .IsValid().Should().Be(expected);
    }

    private async Task AddUserAsync(string id, bool isAdmin, int securityVersion)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RezepteDbContext>();
        db.Users.Add(new Rezepte.Web.Entities.User
        {
            Id = id,
            Username = id,
            PasswordHash = "hash",
            IsAdmin = isAdmin,
            SecurityVersion = securityVersion
        });
        await db.SaveChangesAsync();
    }

    private static ClaimsPrincipal CreatePrincipal(string userId, bool isAdmin, int? securityVersion)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId), new(ClaimTypes.Name, userId) };
        if (securityVersion is not null)
        {
            claims.Add(UserSessionValidator.CreateSecurityVersionClaim(securityVersion.Value));
        }

        if (isAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }
}
