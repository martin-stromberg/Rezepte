using System.ComponentModel.DataAnnotations;

namespace Rezepte.Web.Dtos;

/// <summary>
/// Registers the request.
/// </summary>
/// <param name="Username">The username parameter.</param>
/// <param name="Password">The password parameter.</param>
/// <param name="CreateDemoData">The create demo data parameter.</param>
/// <returns>The result.</returns>
public record RegisterRequest(
    [param: Required] string Username,
    [param: Required, MinLength(6)] string Password,
    bool CreateDemoData = false
);

/// <summary>
/// auths the response.
/// </summary>
/// <param name="UserId">The user id parameter.</param>
/// <param name="Username">The username parameter.</param>
/// <returns>The result.</returns>
public record AuthResponse(
    string UserId,
    string Username
);
