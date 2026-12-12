using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Rezepte.Web.Contracts;
using Rezepte.Web.Security;
using Rezepte.Web.Services;

namespace Rezepte.Web.Controllers;

/// <summary>
/// Authentication endpoints such as registration. Accepts form posts for the website and JSON for API.
/// </summary>
/// <param name="userService">The user service parameter.</param>
/// <param>...</param>
/// <param>...</param>
/// <param>...</param>
/// <returns>The result.</returns>
[ApiController]
[Route("api/[controller]")]
public class AuthController(IUserService userService) : ControllerBase
{
    private const int MinimumPasswordLength = 6;

    private readonly IUserService _userService = userService;

    /// <summary>
    /// Registers a new user from form or JSON payloads. On form post, redirects to /login; otherwise returns JSON response.
    /// </summary>
    /// <remarks>
    /// Form posts must carry a valid antiforgery token (rendered by the registration page). JSON requests are not
    /// simple cross-origin requests and therefore cannot be forged by a foreign site without a CORS preflight;
    /// all other content types are rejected.
    /// </remarks>
    /// <param name="antiforgery">Antiforgery service used to validate form posts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Redirect to /login on form posts or 200 OK with <see cref="AuthResponse"/> for JSON.</returns>
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromServices] IAntiforgery antiforgery, CancellationToken ct)
    {
        string? username = null;
        string? password = null;
        string? email = null;
        var createDemoData = false;

        if (Request.HasFormContentType)
        {
            if (!await antiforgery.IsRequestValidAsync(HttpContext))
            {
                return BadRequest(new { message = "The antiforgery token is missing or invalid." });
            }

            var form = await Request.ReadFormAsync(ct);
            username = form["Username"].FirstOrDefault();
            password = form["Password"].FirstOrDefault();
            email = form["Email"].FirstOrDefault();
            _ = bool.TryParse(form["createDemoData"].FirstOrDefault(), out createDemoData);
        }
        else if (!Request.HasJsonContentType())
        {
            return StatusCode(StatusCodes.Status415UnsupportedMediaType);
        }
        else
        {
            var dto = await Request.ReadFromJsonAsync<RegisterRequest>(cancellationToken: ct);
            if (dto is not null)
            {
                username = dto.Username;
                password = dto.Password;
                email = dto.Email;
                createDemoData = dto.CreateDemoData;
            }
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            if (Request.HasFormContentType)
            {
                return RedirectToRegisterError("Username and password are required.");
            }
            return BadRequest(new { message = "Username and password are required." });
        }

        if (password.Length < MinimumPasswordLength)
        {
            var passwordError = $"The password must be at least {MinimumPasswordLength} characters long.";
            if (Request.HasFormContentType)
            {
                return RedirectToRegisterError(passwordError);
            }
            return BadRequest(new { message = passwordError });
        }

        var (ok, error, user) = await _userService.RegisterAsync(username, password, createDemoData, ct);
        if (!ok || user is null)
        {
            if (Request.HasFormContentType)
            {
                return RedirectToRegisterError(error ?? "Registration failed.");
            }
            return BadRequest(new { message = error ?? "Registration failed." });
        }

        // When form post: redirect to login instead of returning JSON
        if (Request.HasFormContentType)
        {
            return LocalRedirect(Request.PathBase + "/login");
        }

        return Ok(new AuthResponse(user.Id, user.Username, user.Email));
    }

    /// <summary>Form DTO used by the website registration page.</summary>
    /// <param name="Email">The email parameter.</param>
    /// <param name="Username">The username parameter.</param>
    /// <param name="Password">The password parameter.</param>
    /// <param name="CreateDemoData">The create demo data parameter.</param>
    /// <returns>The result.</returns>
    public record RegisterRequestForm(string? Email, string Username, string Password, bool CreateDemoData = false);

    private LocalRedirectResult RedirectToRegisterError(string message)
    {
        return LocalRedirect($"{Request.PathBase}/register?error={Uri.EscapeDataString(message)}");
    }
}
