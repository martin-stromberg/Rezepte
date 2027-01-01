using System.Globalization;
using System.Resources;

namespace Rezepte.Web.Resources;

/// <summary>
/// Marker class for the <see cref="UiStrings"/> shared resource. Also exposes the validation
/// message resources as static properties for <see cref="System.ComponentModel.DataAnnotations.ValidationAttribute"/>s,
/// which cannot have an <see cref="Microsoft.Extensions.Localization.IStringLocalizer{TResource}"/> injected.
/// </summary>
public class UiStrings
{
    private static readonly ResourceManager ResourceManager = new("Rezepte.Web.Resources.UiStrings", typeof(UiStrings).Assembly);

    /// <summary>
    /// Validation message shown when the username field is left empty.
    /// </summary>
    /// <returns>The localized message.</returns>
    public static string UsernameRequired => GetString(nameof(UsernameRequired));

    /// <summary>
    /// Validation message shown when the current password field is left empty.
    /// </summary>
    /// <returns>The localized message.</returns>
    public static string CurrentPasswordRequired => GetString(nameof(CurrentPasswordRequired));

    /// <summary>
    /// Validation message shown when the new password field is left empty.
    /// </summary>
    /// <returns>The localized message.</returns>
    public static string NewPasswordRequired => GetString(nameof(NewPasswordRequired));

    /// <summary>
    /// Validation message shown when the new password is shorter than the required minimum length.
    /// </summary>
    /// <returns>The localized message.</returns>
    public static string NewPasswordTooShort => GetString(nameof(NewPasswordTooShort));

    /// <summary>
    /// Validation message shown when the password confirmation field is left empty.
    /// </summary>
    /// <returns>The localized message.</returns>
    public static string ConfirmPasswordRequired => GetString(nameof(ConfirmPasswordRequired));

    private static string GetString(string name)
        => ResourceManager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
