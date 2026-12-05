using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Rezepte.Web.Security;
using Xunit;

namespace Rezepte.Tests.Security;

/// <summary>
/// Class representing the jwt signing key provider tests.
/// </summary>
public class JwtSigningKeyProviderTests
{
    /// <summary>
    /// Constructor throws outside development when secret is missing or weak.
    /// </summary>
    /// <param name="secret">The secret parameter.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("JWT_KEY")]
    [InlineData("too-short-secret")]
    public void Constructor_ThrowsOutsideDevelopment_WhenSecretIsMissingOrWeak(string? secret)
    {
        var configuration = BuildConfiguration(secret);
        var environment = new TestHostEnvironment(Environments.Production);

        var act = () => new JwtSigningKeyProvider(configuration, environment);

        act.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// Constructor generates ephemeral key in development when secret is missing.
    /// </summary>
    [Fact]
    public void Constructor_GeneratesEphemeralKeyInDevelopment_WhenSecretIsMissing()
    {
        var configuration = BuildConfiguration(null);
        var environment = new TestHostEnvironment(Environments.Development);

        var first = new JwtSigningKeyProvider(configuration, environment);
        var second = new JwtSigningKeyProvider(configuration, environment);

        first.Key.Should().HaveCount(32);
        first.Key.Should().NotEqual(second.Key);
    }

    /// <summary>
    /// Constructor uses configured secret issuer and audience.
    /// </summary>
    [Fact]
    public void Constructor_UsesConfiguredSecretIssuerAndAudience()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = new string('k', JwtSigningKeyProvider.MinimumKeyLength),
                ["Jwt:Issuer"] = "issuer",
                ["Jwt:Audience"] = "audience"
            })
            .Build();

        var provider = new JwtSigningKeyProvider(configuration, new TestHostEnvironment(Environments.Production));

        provider.Issuer.Should().Be("issuer");
        provider.Audience.Should().Be("audience");
        provider.Key.Should().HaveCount(32);
    }

    /// <summary>
    /// Constructor uses the configured lifetime minutes.
    /// </summary>
    [Fact]
    public void Constructor_UsesConfiguredLifetimeMinutes()
    {
        var configuration = BuildConfiguration(ValidSecret, lifetimeMinutes: "120");

        var provider = new JwtSigningKeyProvider(configuration, new TestHostEnvironment(Environments.Production));

        provider.TokenLifetime.Should().Be(TimeSpan.FromMinutes(120));
    }

    /// <summary>
    /// Constructor falls back to the default lifetime when lifetime minutes is missing, empty or whitespace.
    /// </summary>
    /// <param name="lifetimeMinutes">The lifetime minutes parameter.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_UsesDefaultLifetime_WhenLifetimeMinutesMissing(string? lifetimeMinutes)
    {
        var configuration = BuildConfiguration(ValidSecret, lifetimeMinutes);

        var provider = new JwtSigningKeyProvider(configuration, new TestHostEnvironment(Environments.Production));

        provider.TokenLifetime.Should().Be(TimeSpan.FromHours(8));
    }

    /// <summary>
    /// Constructor throws for invalid lifetime minutes in every environment.
    /// </summary>
    /// <param name="lifetimeMinutes">The lifetime minutes parameter.</param>
    /// <param name="environmentName">The environment name parameter.</param>
    [Theory]
    [InlineData("abc", "Development")]
    [InlineData("abc", "Production")]
    [InlineData("0", "Development")]
    [InlineData("0", "Production")]
    [InlineData("-5", "Development")]
    [InlineData("-5", "Production")]
    [InlineData("1.5", "Development")]
    [InlineData("1.5", "Production")]
    public void Constructor_Throws_WhenLifetimeMinutesIsInvalid(string lifetimeMinutes, string environmentName)
    {
        var configuration = BuildConfiguration(ValidSecret, lifetimeMinutes);

        var act = () => new JwtSigningKeyProvider(configuration, new TestHostEnvironment(environmentName));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Jwt:LifetimeMinutes*Jwt__LifetimeMinutes*");
    }

    private const string ValidSecret = "unit-test-signing-secret-0123456789";

    private static IConfiguration BuildConfiguration(string? secret, string? lifetimeMinutes = null)
    {
        var values = new Dictionary<string, string?> { ["Jwt:Key"] = secret };
        if (lifetimeMinutes is not null)
        {
            values["Jwt:LifetimeMinutes"] = lifetimeMinutes;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Rezepte.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
            = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
