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
        public async Task<IActionResult> GetToken([FromServices] IUserService users, CancellationToken ct)
        {
            var userId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            // Claims from the cookie may be stale; the token reflects the stored user.
            var user = await users.GetByIdAsync(userId, ct);
            if (user is null)
                return Unauthorized();

            var token = _tokenService.CreateToken(user.Id, user.Username, user.IsAdmin);
            return Ok(new { token });
        }
    }
}
