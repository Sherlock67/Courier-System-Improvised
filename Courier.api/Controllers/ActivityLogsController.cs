using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.api.Controllers
{
    [Route("api/[controller]")]
    public class ActivityLogsController : ApiControllerBase
    {
        private readonly IActivityLogService _activityLogService;

        public ActivityLogsController(IActivityLogService activityLogService)
        {
            _activityLogService = activityLogService;
        }

        /// <summary>Returns activity logs across all users (admin only), with paging.</summary>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] Guid? userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
            => Ok(await _activityLogService.GetAsync(userId, page, pageSize));

        /// <summary>Returns the current user's own activity log.</summary>
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMine([FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        {
            if (CurrentUserId is not Guid userId) return Unauthorized();
            return Ok(await _activityLogService.GetAsync(userId, page, pageSize));
        }
    }
}
