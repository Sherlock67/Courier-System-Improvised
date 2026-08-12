using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    /// <summary>
    /// Pickup management. Merchants raise pickup requests; admins schedule them and
    /// assign a rider (delivery agent); the rider (or an admin) confirms collection.
    /// All three roles can review pickup history.
    /// </summary>
    [Authorize(Roles = "Admin,Merchant,DeliveryAgent")]
    public class PickupController : Controller
    {
        private const int PageSize = 20;

        private readonly IPickupService _pickups;
        private readonly IMerchantService _merchants;

        public PickupController(IPickupService pickups, IMerchantService merchants)
        {
            _pickups = pickups;
            _merchants = merchants;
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

        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsMerchant => User.IsInRole("Merchant");
        private bool IsRider => User.IsInRole("DeliveryAgent");

        private async Task<Guid?> CurrentMerchantIdAsync()
        {
            var result = await _merchants.GetByUserIdAsync(CurrentUserId);
            return result.Success && result.Data is not null ? result.Data.MerchantId : null;
        }

        // ---- Listing (active pipeline) ----

        [HttpGet]
        public Task<IActionResult> Index(string? status, int page = 1) => ListAsync(status, page, history: false);

        // ---- Listing (history / terminal) ----

        [HttpGet]
        public Task<IActionResult> History(string? status, int page = 1) => ListAsync(status, page, history: true);

        private async Task<IActionResult> ListAsync(string? status, int page, bool history)
        {
            if (page < 1) page = 1;
            // History defaults to Completed when no explicit status is chosen.
            if (history && string.IsNullOrWhiteSpace(status)) status = "Completed";

            IReadOnlyList<PickupDto> pickups;
            string title, subtitle;
            var showRequester = false;
            var canRequest = false;

            if (IsAdmin)
            {
                pickups = await _pickups.GetAllAsync(status, page, PageSize);
                title = history ? "Pickup history" : "All pickups";
                subtitle = history ? "Completed and cancelled pickups." : "Every pickup request across merchants.";
                showRequester = true;
            }
            else if (IsMerchant)
            {
                var merchantId = await CurrentMerchantIdAsync();
                if (merchantId is null) return Forbid();
                pickups = await _pickups.GetForMerchantAsync(merchantId.Value, status, page, PageSize);
                title = history ? "Pickup history" : "My pickups";
                subtitle = history ? "Your completed and cancelled pickups." : "Pickup requests you've raised.";
                canRequest = true;
            }
            else // rider
            {
                pickups = await _pickups.GetForRiderAsync(CurrentUserId, status, page, PageSize);
                title = history ? "Pickup history" : "Assigned pickups";
                subtitle = history ? "Pickups you've completed." : "Pickups assigned to you for collection.";
            }

            return View("Index", new PickupListViewModel
            {
                Pickups = pickups,
                Page = page,
                HasNextPage = pickups.Count == PageSize,
                Title = title,
                Subtitle = subtitle,
                Status = status,
                CanRequest = canRequest,
                ShowRequester = showRequester,
                IsHistory = history
            });
        }

        // ---- Pickup request ----

        [HttpGet]
        [Authorize(Roles = "Merchant,Admin")]
        public async Task<IActionResult> Request()
        {
            var vm = new PickupRequestViewModel();
            var merchantId = IsMerchant ? await CurrentMerchantIdAsync() : null;
            if (IsMerchant && merchantId is not null)
            {
                var result = await _merchants.GetByUserIdAsync(CurrentUserId);
                if (result.Success && result.Data is not null)
                {
                    vm.ContactName = result.Data.ContactPerson ?? result.Data.BusinessName;
                    vm.ContactPhone = result.Data.BusinessPhone ?? string.Empty;
                    vm.PickupAddress = result.Data.BusinessAddress ?? string.Empty;
                }
                vm.LinkableParcels = await _pickups.GetLinkableOrdersForMerchantAsync(merchantId.Value);
            }
            return View(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Merchant,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Request(PickupRequestViewModel model)
        {
            var merchantId = IsMerchant ? await CurrentMerchantIdAsync() : null;
            if (IsMerchant && merchantId is null) return Forbid();

            if (!ModelState.IsValid)
            {
                if (merchantId is not null)
                    model.LinkableParcels = await _pickups.GetLinkableOrdersForMerchantAsync(merchantId.Value);
                return View(model);
            }

            var result = await _pickups.CreateAsync(new CreatePickupRequest
            {
                ContactName = model.ContactName,
                ContactPhone = model.ContactPhone,
                PickupAddress = model.PickupAddress,
                ItemCount = model.ItemCount,
                Notes = model.Notes
            }, CurrentUserId, merchantId, model.SelectedOrderIds, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create pickup request.");
                if (merchantId is not null)
                    model.LinkableParcels = await _pickups.GetLinkableOrdersForMerchantAsync(merchantId.Value);
                return View(model);
            }

            TempData["Success"] = $"Pickup {result.Data.PickupNumber} requested.";
            return RedirectToAction(nameof(Details), new { id = result.Data.PickupId });
        }

        // ---- Details ----

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var result = await _pickups.GetByIdAsync(id);
            if (!result.Success || result.Data is null) return NotFound();

            var pickup = result.Data;
            if (!await CanAccessAsync(pickup)) return Forbid();

            var isActive = pickup.Status is not ("Completed" or "Cancelled");
            var isAssignedRider = IsRider && pickup.AssignedRiderId == CurrentUserId;

            return View(new PickupDetailsViewModel
            {
                Pickup = pickup,
                Riders = IsAdmin ? await _pickups.GetRidersAsync() : new List<RiderOption>(),
                CanManage = IsAdmin && isActive,
                CanConfirm = (IsAdmin || isAssignedRider) && pickup.Status == "Assigned",
                CanCancel = isActive && (IsAdmin || (IsMerchant && await OwnsAsync(pickup))),
                LinkedParcels = await _pickups.GetLinkedParcelsAsync(id)
            });
        }

        // ---- Scheduling ----

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Schedule(Guid id, DateTime scheduledDate, string timeSlot)
        {
            var result = await _pickups.ScheduleAsync(id, new SchedulePickupRequest
            {
                ScheduledDate = scheduledDate,
                TimeSlot = timeSlot ?? string.Empty
            }, CurrentUserId, ClientIp);

            TempData[result.Success ? "Success" : "Error"] =
                result.Success ? "Pickup scheduled." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- Assign rider ----

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(Guid id, Guid riderId)
        {
            var result = await _pickups.AssignRiderAsync(id, riderId, CurrentUserId, ClientIp);
            TempData[result.Success ? "Success" : "Error"] =
                result.Success ? "Rider assigned." : result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- Confirmation ----

        [HttpPost]
        [Authorize(Roles = "Admin,DeliveryAgent")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(Guid id, string? notes)
        {
            var result = await _pickups.GetByIdAsync(id);
            if (!result.Success || result.Data is null) return NotFound();
            if (IsRider && result.Data.AssignedRiderId != CurrentUserId) return Forbid();

            var confirm = await _pickups.ConfirmAsync(id, notes, CurrentUserId, ClientIp);
            TempData[confirm.Success ? "Success" : "Error"] =
                confirm.Success ? "Pickup confirmed as collected." : confirm.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- Cancel ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var result = await _pickups.GetByIdAsync(id);
            if (!result.Success || result.Data is null) return NotFound();

            if (!(IsAdmin || (IsMerchant && await OwnsAsync(result.Data)))) return Forbid();

            var cancel = await _pickups.CancelAsync(id, CurrentUserId, ClientIp);
            TempData[cancel.Success ? "Success" : "Error"] =
                cancel.Success ? "Pickup cancelled." : cancel.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---- access helpers ----

        private async Task<bool> CanAccessAsync(PickupDto pickup)
        {
            if (IsAdmin) return true;
            if (IsRider) return pickup.AssignedRiderId == CurrentUserId;
            if (IsMerchant) return await OwnsAsync(pickup);
            return false;
        }

        private async Task<bool> OwnsAsync(PickupDto pickup)
        {
            var merchantId = await CurrentMerchantIdAsync();
            return merchantId is not null && pickup.MerchantId == merchantId;
        }
    }
}
