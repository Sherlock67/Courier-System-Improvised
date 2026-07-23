using System.Security.Claims;
using Courier.BusinessLayer.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IAnalyticsService _analyticsService;

        public DashboardController(IAnalyticsService analyticsService)
        {
            _analyticsService = analyticsService;
        }

        // A single /Dashboard entry point that adapts to the signed-in user's role.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Admin"))
                return View(await _analyticsService.GetAdminDashboardAsync());

            if (User.IsInRole("Customer"))
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(raw, out var customerId))
                    return Challenge();
                return View("Customer", await _analyticsService.GetCustomerDashboardAsync(customerId));
            }

            // Merchants have their own dashboard; everyone else goes home.
            if (User.IsInRole("Merchant"))
                return RedirectToAction("Dashboard", "Merchant");

            return RedirectToAction("Index", "Home");
        }
    }
}
