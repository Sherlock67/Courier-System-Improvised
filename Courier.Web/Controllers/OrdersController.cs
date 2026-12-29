using System.Security.Claims;
using Courier.BusinessLayer.Common;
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
        private readonly IReturnService _returnService;

        public OrdersController(IOrderService orderService, ICustomerService customerService, IReturnService returnService)
        {
            _orderService = orderService;
            _customerService = customerService;
            _returnService = returnService;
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
            var order = await LoadOwnOrderAsync(id);
            if (order is null) return NotFound();
            return View(await BuildDetailsAsync(order));
        }

        // ---- Cancel ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(CancelOrderViewModel model)
        {
            var result = await _orderService.CancelAsync(model.Id, CurrentUserId,
                ownerCustomerId: CurrentUserId, reason: model.Reason, ip: ClientIp);

            if (result.ErrorType == ErrorType.NotFound) return NotFound();

            if (result.Success)
                TempData["Success"] = $"Order {result.Data!.OrderNumber} was cancelled.";
            else
                TempData["Error"] = result.Error ?? "Could not cancel the order.";

            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        // ---- Return a delivered parcel ----

        [HttpGet]
        public async Task<IActionResult> RequestReturn(Guid id)
        {
            var order = await LoadOwnOrderAsync(id);
            if (order is null) return NotFound();

            var details = await BuildDetailsAsync(order);
            if (!details.CanRequestReturn)
            {
                TempData["Error"] = "This parcel can't be returned right now.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(new ReturnRequestViewModel
            {
                OrderId = id,
                Order = order,
                ReasonOptions = BuildReasonOptions(null)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestReturn(ReturnRequestViewModel model)
        {
            var order = await LoadOwnOrderAsync(model.OrderId);
            if (order is null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.Order = order;
                model.ReasonOptions = BuildReasonOptions(model.Reason);
                return View(model);
            }

            var result = await _returnService.RequestForCustomerAsync(model.OrderId, CurrentUserId,
                new CreateReturnRequest { Reason = model.Reason, Notes = model.Notes }, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not raise the return.");
                model.Order = order;
                model.ReasonOptions = BuildReasonOptions(model.Reason);
                return View(model);
            }

            TempData["Success"] = $"Return {result.Data.ReturnNumber} requested. We'll review it and be in touch.";
            return RedirectToAction(nameof(Details), new { id = model.OrderId });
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

        private async Task<OrderDto?> LoadOwnOrderAsync(Guid id)
        {
            var result = await _orderService.GetByIdAsync(id);
            return result.Success && result.Data is not null && result.Data.CustomerId == CurrentUserId
                ? result.Data
                : null;
        }

        private async Task<OrderDetailsViewModel> BuildDetailsAsync(OrderDto order)
        {
            var latestReturn = await _returnService.GetLatestForOrderAsync(order.OrderId);
            var returnOpen = latestReturn is { Status: "Requested" or "Approved" };

            var deliveredAt = order.DeliveredAtUtc ?? DateTime.UtcNow;
            var inWindow = DateTime.UtcNow <= deliveredAt.AddDays(ReturnService.CustomerReturnWindowDays);

            return new OrderDetailsViewModel
            {
                Order = order,
                Return = latestReturn,
                ReturnWindowDays = ReturnService.CustomerReturnWindowDays,
                CanCancel = Enum.TryParse<Courier.DataAccessLayer.Model.OrderStatus>(order.Status, out var st)
                            && OrderService.IsCancellable(st),
                CanRequestReturn = order.Status is "Delivered" or "PartiallyDelivered" && inWindow && !returnOpen
            };
        }

        private IEnumerable<SelectListItem> BuildReasonOptions(string? selected)
            => _returnService.GetCustomerReasons().Select(r => new SelectListItem
            {
                Text = r.Label, Value = r.Value, Selected = r.Value == selected
            });

        private async Task<IEnumerable<SelectListItem>> BuildAddressOptionsAsync()
        {
            var addresses = await _customerService.GetAddressesAsync(CurrentUserId);
            return addresses.Select(a => new SelectListItem(
                $"{a.Label}: {a.AddressLine1}, {a.City}",
                $"{a.AddressLine1}, {(string.IsNullOrWhiteSpace(a.AddressLine2) ? "" : a.AddressLine2 + ", ")}{a.City}{(string.IsNullOrWhiteSpace(a.State) ? "" : ", " + a.State)} {a.PostalCode}, {a.Country}".Trim()));
        }
    }
}
