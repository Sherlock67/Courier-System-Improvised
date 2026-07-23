using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    [Route("api/[controller]")]
    public class PasswordController : ApiControllerBase
    {
        private readonly IPasswordResetService _passwordResetService;

        public PasswordController(IPasswordResetService passwordResetService)
        {
            _passwordResetService = passwordResetService;
        }

        /// <summary>Starts the forgot-password flow and issues a single-use reset token.</summary>
        [AllowAnonymous]
        [HttpPost("forgot")]
        public async Task<IActionResult> Forgot([FromBody] ForgotPasswordRequest request)
            => FromResult(await _passwordResetService.RequestResetAsync(request, ClientIp));

        /// <summary>Completes a password reset using a valid token.</summary>
        [AllowAnonymous]
        [HttpPost("reset")]
        public async Task<IActionResult> Reset([FromBody] ResetPasswordRequest request)
        {
            var result = await _passwordResetService.ResetAsync(request, ClientIp);
            return FromResult(result, new { message = "Password has been reset." });
        }
    }
}
