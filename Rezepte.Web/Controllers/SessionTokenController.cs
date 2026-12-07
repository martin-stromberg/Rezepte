using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rezepte.Web.Services;

namespace Rezepte.Web.Controllers
{
    /// <summary>
    /// Represents the session token controller class.
    /// </summary>
    [ApiController]
    [Route("api/session")]
    public class SessionTokenController : ControllerBase
    {
        private readonly ITokenService _tokenService;

        /// <summary>
        /// Initializes a new instance of the <see cref="SessionTokenController"/> class.
        /// </summary>
        /// <param name="tokenService">The token service parameter.</param>
        public SessionTokenController(ITokenService tokenService)
        {
            _tokenService = tokenService ?? throw new ArgumentNullException(nameof(tokenService));
        }

        // Issues a JWT for client-side uploads; lifetime is configurable via Jwt:LifetimeMinutes; protected via cookie auth
        /// <summary>
        /// Gets the token.
        /// </summary>
        /// <returns>The result.</returns>
        [HttpGet("token")]
        [Authorize]
        public IActionResult GetToken()
        {
            var user = HttpContext.User;
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? user.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var username = user.Identity?.Name ?? userId;
            var isAdmin = user.IsInRole("Admin");

            var token = _tokenService.CreateToken(userId, username, isAdmin);
            return Ok(new { token });
        }
    }
}
