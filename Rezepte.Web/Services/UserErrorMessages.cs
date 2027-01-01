using Microsoft.Extensions.Localization;
using Rezepte.Web.Resources;
using Rezepte.Web.Services.Validation;

namespace Rezepte.Web.Services;

/// <summary>
/// Translates the known English service and validation messages of <see cref="UserService"/> and
/// <see cref="UsernameValidator"/> into localized, specific user-facing texts. Shared by the registration
/// form path and the profile and admin user management view models so the mapping exists only once.
/// </summary>
public static class UserErrorMessages
{
    /// <summary>
    /// Translates a known service error message into a localized, specific text.
    /// </summary>
    /// <param name="serviceMessage">The English error message returned by the service layer, or null.</param>
    /// <param name="localizer">Localizer used to resolve the specific text.</param>
    /// <returns>The localized text for a known message; otherwise null so callers can fall back to a generic message.</returns>
    public static LocalizedString? TryTranslate(string? serviceMessage, IStringLocalizer<UiStrings> localizer) => serviceMessage switch
    {
        UsernameValidator.LengthMessage => localizer["UsernameLengthInvalid"],
        UsernameValidator.CharactersMessage => localizer["UsernameCharactersInvalid"],
        UsernameValidator.ReservedMessage => localizer["UsernameReserved"],
        UsernameValidator.GenericBlockedMessage => localizer["UsernameBlocked"],
        UsernameValidator.IpOrDomainMessage => localizer["UsernameIsIpOrDomain"],
        UserService.UsernameTakenMessage => localizer["UsernameTaken"],
        UserService.CurrentPasswordIncorrectMessage => localizer["CurrentPasswordIncorrect"],
        UserService.NewPasswordTooShortMessage => localizer["NewPasswordTooShort", string.Empty, 6],
        _ => null,
    };
}
