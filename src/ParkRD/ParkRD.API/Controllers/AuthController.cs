using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ParkRD.API.Authentication;
using ParkRD.Application.Contract;
using ParkRD.Application.Dtos;

namespace ParkRD.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class AuthController : ControllerBase
    {
        private readonly IUserAuthenticationService _authenticationService;

        public AuthController(IUserAuthenticationService authenticationService)
        {
            _authenticationService = authenticationService;
        }

        [AllowAnonymous]
        [HttpGet("csrf")]
        public IActionResult GetCsrfToken([FromServices] IAntiforgery antiforgery)
        {
            return Ok(new { Token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
        }

        [AllowAnonymous]
        [EnableRateLimiting("login")]
        [HttpPost("login")]
        public async Task<ActionResult<SessionDto>> Login(LoginDto request)
        {
            var result = _authenticationService.Login(request);
            if (!result.Success)
            {
                return Unauthorized(result.Message);
            }

            var (session, securityStamp) = result.Data;
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, session.Id.ToString()),
                new Claim(ClaimTypes.Name, session.Name),
                new Claim(ClaimTypes.Role, session.Role),
                new Claim(UserClaims.SecurityStamp, securityStamp.ToString())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

            return Ok(session);
        }

        [HttpGet("session")]
        public ActionResult<SessionDto> GetSession()
        {
            return Ok(new SessionDto
            {
                Id = User.GetUserId(),
                Name = User.Identity?.Name ?? string.Empty,
                Role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty
            });
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return NoContent();
        }
    }
}
