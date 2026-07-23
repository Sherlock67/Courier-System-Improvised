using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    public class ProfileController : ApiControllerBase
    {
        private readonly IProfileService _profileService;

        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        /// <summary>Returns the current authenticated user's profile.</summary>
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return FromResult(await _profileService.GetAsync(userId));
        }

        /// <summary>Updates the current user's own profile details.</summary>
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] UpdateProfileRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return FromResult(await _profileService.UpdateAsync(userId, request, ClientIp));
        }

        /// <summary>Changes the current user's own password.</summary>
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            var result = await _profileService.ChangePasswordAsync(userId, request, ClientIp);
            return FromResult(result, new { message = "Password changed." });
        }
    }
}
