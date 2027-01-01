using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Resources;
using Xunit;

namespace Rezepte.Tests.Resources;

/// <summary>
/// Verifies that the static validation message properties on <see cref="UiStrings"/> read their
/// text from the <c>UiStrings.resx</c> resource, the same source <see cref="Microsoft.Extensions.Localization.IStringLocalizer{UiStrings}"/> uses.
/// Expected texts are hardcoded (rather than compared against a second localizer lookup) because
/// both <see cref="UiStrings"/>'s static properties and a plain localizer indexer fall back to
/// returning the bare resource key name when a key is missing, so comparing the two sides against
/// each other would not catch a deleted or renamed resx key.
/// </summary>
public sealed class UiStringsTests
{
    /// <summary>
    /// Every static validation message property returns its known, hardcoded German text.
    /// </summary>
    [Fact]
    public void ValidationTexts_ShouldComeFromResource()
    {
        UiStrings.UsernameRequired.Should().Be("Bitte einen Benutzernamen eingeben.");
        UiStrings.CurrentPasswordRequired.Should().Be("Bitte das aktuelle Passwort eingeben.");
        UiStrings.NewPasswordRequired.Should().Be("Bitte ein neues Passwort eingeben.");
        UiStrings.NewPasswordTooShort.Should().Be("Das neue Passwort muss mindestens {1} Zeichen lang sein.");
        UiStrings.ConfirmPasswordRequired.Should().Be("Bitte das neue Passwort bestätigen.");
    }

    /// <summary>
    /// <see cref="UiStrings.NewPasswordTooShort"/> is a raw, unformatted resource value (its own
    /// static property never substitutes placeholders); when the same resource key is resolved
    /// through a localizer with the arguments <see cref="System.ComponentModel.DataAnnotations.MinLengthAttribute"/>
    /// validation supplies ({0} = field display name, {1} = minimum length), the placeholder
    /// actually renders as the configured minimum length.
    /// </summary>
    [Fact]
    public void NewPasswordTooShort_ShouldFormatMinimumLength_WhenResolvedThroughLocalizer()
    {
        var localizer = LocalizerTestFactory.Create();

        localizer["NewPasswordTooShort", string.Empty, 6].Value
            .Should().Be("Das neue Passwort muss mindestens 6 Zeichen lang sein.");
    }
}
