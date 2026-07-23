using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ActivityLogsController : Controller
    {
        private readonly IActivityLogService _activityLogService;

        public ActivityLogsController(IActivityLogService activityLogService)
        {
            _activityLogService = activityLogService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(Guid? userId, int page = 1, int pageSize = 50)
        {
            if (page < 1) page = 1;
            var logs = await _activityLogService.GetAsync(userId, page, pageSize);

            return View(new AdminActivityLogViewModel
            {
                Logs = logs,
                UserId = userId,
                Page = page,
                PageSize = pageSize,
                HasNextPage = logs.Count == pageSize
            });
        }
    }
}
