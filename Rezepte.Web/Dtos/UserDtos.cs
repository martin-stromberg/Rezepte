using System.ComponentModel.DataAnnotations;

namespace Rezepte.Web.Dtos;

/// <summary>
/// users the profile dto.
/// </summary>
/// <param name="Id">The id parameter.</param>
/// <param name="Username">The username parameter.</param>
/// <returns>The result.</returns>
public record UserProfileDto(
    string Id,
    string Username
);

/// <summary>
/// Updates the profile request.
/// </summary>
/// <param name="Username">The username parameter.</param>
/// <returns>The result.</returns>
public record UpdateProfileRequest(
    [param: Required] string Username
);

/// <summary>
/// changes the password request.
/// </summary>
/// <param name="CurrentPassword">The current password parameter.</param>
/// <param name="NewPassword">The new password parameter.</param>
/// <returns>The result.</returns>
public record ChangePasswordRequest(
    [param: Required] string CurrentPassword,
    [param: Required, MinLength(6)] string NewPassword
);
