using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Courier.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Controllers
{
    public class MerchantController : Controller
    {
        private readonly IMerchantService _merchantService;
        private readonly IOrderService _orderService;
        private readonly ICustomerService _customerService;
        private readonly IAnalyticsService _analyticsService;

        public MerchantController(
            IMerchantService merchantService,
            IOrderService orderService,
            ICustomerService customerService,
            IAnalyticsService analyticsService)
        {
            _merchantService = merchantService;
            _orderService = orderService;
            _customerService = customerService;
            _analyticsService = analyticsService;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        private Guid CurrentUserId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
            }
        }

        // ---- Registration ----

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction(nameof(Dashboard));
            return View(new MerchantRegisterViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(MerchantRegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _merchantService.RegisterAsync(new MerchantRegisterRequest
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Username = model.Username,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                Password = model.Password,
                BusinessName = model.BusinessName,
                ContactPerson = model.ContactPerson,
                BusinessEmail = model.BusinessEmail,
                BusinessPhone = model.BusinessPhone,
                BusinessAddress = model.BusinessAddress
            }, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Registration failed.");
                return View(model);
            }

            await AuthCookieHelper.SignInAsync(HttpContext, new UserDto
            {
                UserId = result.Data.UserId,
                Username = result.Data.Username,
                Email = result.Data.Email,
                FirstName = model.FirstName,
                Role = "Merchant"
            });

            TempData["Success"] = "Your merchant account is ready.";
            return RedirectToAction(nameof(Dashboard));
        }

        // ---- Dashboard / profile ----

        [HttpGet]
        [Authorize(Roles = "Merchant")]
        public async Task<IActionResult> Dashboard()
        {
            var merchant = await _merchantService.GetByUserIdAsync(CurrentUserId);
            if (!merchant.Success || merchant.Data is null)
                return NotFound();

            var analytics = await _analyticsService.GetMerchantDashboardAsync(merchant.Data.MerchantId);
            return View(new MerchantDashboardViewModel { Merchant = merchant.Data, Analytics = analytics });
        }

        [HttpGet]
        [Authorize(Roles = "Merchant")]
        public async Task<IActionResult> Edit()
        {
            var merchant = await _merchantService.GetByUserIdAsync(CurrentUserId);
            if (!merchant.Success || merchant.Data is null)
                return NotFound();

            var d = merchant.Data;
            return View(new MerchantEditViewModel
            {
                BusinessName = d.BusinessName,
                ContactPerson = d.ContactPerson,
                BusinessEmail = d.BusinessEmail,
                BusinessPhone = d.BusinessPhone,
                BusinessAddress = d.BusinessAddress
            });
        }

        [HttpPost]
        [Authorize(Roles = "Merchant")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(MerchantEditViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _merchantService.UpdateAsync(CurrentUserId, new UpdateMerchantRequest
            {
                BusinessName = model.BusinessName,
                ContactPerson = model.ContactPerson,
                BusinessEmail = model.BusinessEmail,
                BusinessPhone = model.BusinessPhone,
                BusinessAddress = model.BusinessAddress
            }, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Update failed.");
                return View(model);
            }

            TempData["Success"] = "Business profile updated.";
            return RedirectToAction(nameof(Dashboard));
        }

        // ---- Orders ----

        [HttpGet]
        [Authorize(Roles = "Merchant")]
        public async Task<IActionResult> Orders(int page = 1)
        {
            var merchant = await _merchantService.GetByUserIdAsync(CurrentUserId);
            if (!merchant.Success || merchant.Data is null)
                return NotFound();

            const int pageSize = 20;
            var orders = await _orderService.GetForMerchantAsync(merchant.Data.MerchantId, page, pageSize);
            return View(new MerchantOrdersViewModel
            {
                Orders = orders,
                Page = page,
                HasNextPage = orders.Count == pageSize
            });
        }

        [HttpGet]
        [Authorize(Roles = "Merchant")]
        public async Task<IActionResult> CreateOrder()
            => View(new MerchantCreateOrderViewModel { CustomerOptions = await BuildCustomerOptionsAsync() });

        [HttpPost]
        [Authorize(Roles = "Merchant")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(MerchantCreateOrderViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.CustomerOptions = await BuildCustomerOptionsAsync();
                return View(model);
            }

            var merchant = await _merchantService.GetByUserIdAsync(CurrentUserId);
            if (!merchant.Success || merchant.Data is null)
                return NotFound();

            var result = await _orderService.CreateAsync(new CreateOrderRequest
            {
                CustomerId = model.CustomerId,
                RecipientName = model.RecipientName,
                RecipientPhone = model.RecipientPhone,
                DeliveryAddress = model.DeliveryAddress,
                ItemDescription = model.ItemDescription,
                Amount = model.Amount,
                CodAmount = model.CodAmount
            }, model.CustomerId, merchant.Data.MerchantId, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create order.");
                model.CustomerOptions = await BuildCustomerOptionsAsync();
                return View(model);
            }

            TempData["Success"] = $"Order {result.Data.OrderNumber} created.";
            return RedirectToAction(nameof(Orders));
        }

        private async Task<IEnumerable<SelectListItem>> BuildCustomerOptionsAsync()
        {
            var customers = await _customerService.SearchAsync(null, 1, 200);
            return customers.Select(c => new SelectListItem(
                $"{c.FirstName} {c.LastName} ({c.Email})", c.UserId.ToString()));
        }
    }
}
