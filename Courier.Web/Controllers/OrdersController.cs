using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Controllers
{
    /// <summary>Customer self-service: book deliveries and view order history.</summary>
    [Authorize(Roles = "Customer")]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly ICustomerService _customerService;

        public OrdersController(IOrderService orderService, ICustomerService customerService)
        {
            _orderService = orderService;
            _customerService = customerService;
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

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            const int pageSize = 20;
            var orders = await _orderService.GetForCustomerAsync(CurrentUserId, page, pageSize);
            return View(new CustomerOrdersViewModel
            {
                Orders = orders,
                Page = page,
                HasNextPage = orders.Count == pageSize
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var result = await _orderService.GetByIdAsync(id);
            if (!result.Success || result.Data is null || result.Data.CustomerId != CurrentUserId)
                return NotFound();
            return View(result.Data);
        }

        [HttpGet]
        public async Task<IActionResult> Book()
            => View(new OrderBookViewModel { SavedAddresses = await BuildAddressOptionsAsync() });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(OrderBookViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.SavedAddresses = await BuildAddressOptionsAsync();
                return View(model);
            }

            var result = await _orderService.CreateAsync(new CreateOrderRequest
            {
                RecipientName = model.RecipientName,
                RecipientPhone = model.RecipientPhone,
                DeliveryAddress = model.DeliveryAddress,
                ItemDescription = model.ItemDescription,
                Amount = model.Amount,
                CodAmount = model.CodAmount
            }, CurrentUserId, merchantId: null, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not book order.");
                model.SavedAddresses = await BuildAddressOptionsAsync();
                return View(model);
            }

            TempData["Success"] = $"Order {result.Data.OrderNumber} booked.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IEnumerable<SelectListItem>> BuildAddressOptionsAsync()
        {
            var addresses = await _customerService.GetAddressesAsync(CurrentUserId);
            return addresses.Select(a => new SelectListItem(
                $"{a.Label}: {a.AddressLine1}, {a.City}",
                $"{a.AddressLine1}, {(string.IsNullOrWhiteSpace(a.AddressLine2) ? "" : a.AddressLine2 + ", ")}{a.City}{(string.IsNullOrWhiteSpace(a.State) ? "" : ", " + a.State)} {a.PostalCode}, {a.Country}".Trim()));
        }
    }
}
