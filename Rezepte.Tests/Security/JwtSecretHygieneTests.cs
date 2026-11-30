using System.Text.Json;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Security;
using Xunit;

namespace Rezepte.Tests.Security;

/// <summary>
/// Class representing the jwt secret hygiene tests.
/// </summary>
public class JwtSecretHygieneTests
{
    /// <summary>
    /// Shipped app settings should not contain a usable jwt key.
    /// </summary>
    [Fact]
    public void ShippedAppSettings_ShouldNotContainAUsableJwtKey()
    {
        var appSettings = RepositoryPaths.ReadRepositoryFile("Rezepte.Web", "appsettings.json");

        appSettings.Should().NotContain("dev-super-secret-key-change");

        using var document = JsonDocument.Parse(appSettings);

        string? key = null;
        if (document.RootElement.TryGetProperty("Jwt", out var jwtSection)
            && jwtSection.TryGetProperty("Key", out var keyElement)
            && keyElement.ValueKind == JsonValueKind.String)
        {
            key = keyElement.GetString();
        }

        var isNotUsable = string.IsNullOrWhiteSpace(key) || key == JwtSigningKeyProvider.PlaceholderKey;
        isNotUsable.Should().BeTrue(
            "the shipped appsettings.json must not contain a usable Jwt:Key secret (found '{0}')",
            key);
    }
}
