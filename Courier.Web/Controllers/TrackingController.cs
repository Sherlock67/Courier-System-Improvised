using System.Security.Claims;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    /// <summary>
    /// Customer self-service parcel tracking: look a parcel up by its tracking number,
    /// follow the delivery timeline and current location, and browse past deliveries.
    /// Every lookup is scoped to the signed-in customer's own parcels.
    /// </summary>
    [Authorize(Roles = "Customer")]
    public class TrackingController : Controller
    {
        private readonly ITrackingService _tracking;

        public TrackingController(ITrackingService tracking)
        {
            _tracking = tracking;
        }

        private Guid CurrentUserId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
            }
        }

        [HttpGet]
        public async Task<IActionResult> Index()
            => View(new TrackingSearchViewModel
            {
                ActiveParcels = await _tracking.GetActiveParcelsAsync(CurrentUserId)
            });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(TrackingSearchViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Resolve here so an unknown number reports back on the search form
                // instead of bouncing the customer to an empty details page.
                var result = await _tracking.TrackAsync(model.TrackingNumber!, CurrentUserId);
                if (result.Success && result.Data is not null)
                    return RedirectToAction(nameof(Details), new { id = result.Data.Parcel.TrackingNumber });

                ModelState.AddModelError(nameof(model.TrackingNumber),
                    result.Error ?? "No parcel found with that tracking number.");
            }

            model.ActiveParcels = await _tracking.GetActiveParcelsAsync(CurrentUserId);
            return View(model);
        }

        /// <summary>Tracking detail for one parcel; <paramref name="id"/> is the tracking number.</summary>
        [HttpGet]
        public async Task<IActionResult> Details(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return RedirectToAction(nameof(Index));

            var result = await _tracking.TrackAsync(id, CurrentUserId);
            if (!result.Success || result.Data is null)
            {
                TempData["Error"] = result.Error ?? "No parcel found with that tracking number.";
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }

        [HttpGet]
        public async Task<IActionResult> History(int page = 1)
            => View(await _tracking.GetDeliveryHistoryAsync(CurrentUserId, page));
    }
}
