using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    [Route("api/[controller]")]
    public class AuthController : ApiControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>Public self-registration. New accounts get the Customer role.</summary>
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
            => FromResult(await _authService.RegisterAsync(request, ClientIp));

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
            => FromResult(await _authService.LoginAsync(request, ClientIp));

        /// <summary>Exchanges a valid refresh token for a new access/refresh token pair.</summary>
        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
            => FromResult(await _authService.RefreshAsync(request.RefreshToken, ClientIp));

        /// <summary>Revokes the supplied refresh token for the current user.</summary>
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
        {
            if (CurrentUserId is not Guid userId)
                return Unauthorized();

            var result = await _authService.LogoutAsync(request.RefreshToken, userId, ClientIp);
            return FromResult(result, new { message = "Logged out." });
        }
    }
}
