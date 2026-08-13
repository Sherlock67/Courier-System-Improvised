using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    /// <summary>
    /// Public, anonymous parcel tracking. Anyone with a tracking number — typically the
    /// recipient, who is not a registered user — can look up a parcel's delivery timeline.
    /// The lookup is not scoped to a customer; the detail view only exposes non-sensitive
    /// information (status, timeline, estimated delivery), with recipient details masked.
    /// </summary>
    [AllowAnonymous]
    public class TrackController : Controller
    {
        private readonly ITrackingService _tracking;

        public TrackController(ITrackingService tracking)
        {
            _tracking = tracking;
        }

        [HttpGet]
        public IActionResult Index() => View(new TrackingSearchViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(TrackingSearchViewModel model)
        {
            if (ModelState.IsValid)
            {
                // customerId: null → any parcel may be looked up by its number.
                var result = await _tracking.TrackAsync(model.TrackingNumber!, customerId: null);
                if (result.Success && result.Data is not null)
                    return RedirectToAction(nameof(Details), new { id = result.Data.Parcel.TrackingNumber });

                ModelState.AddModelError(nameof(model.TrackingNumber),
                    result.Error ?? "No parcel found with that tracking number.");
            }

            return View(model);
        }

        /// <summary>Public tracking detail for one parcel; <paramref name="id"/> is the tracking number.</summary>
        [HttpGet]
        public async Task<IActionResult> Details(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return RedirectToAction(nameof(Index));

            var result = await _tracking.TrackAsync(id, customerId: null);
            if (!result.Success || result.Data is null)
            {
                TempData["Error"] = result.Error ?? "No parcel found with that tracking number.";
                return RedirectToAction(nameof(Index));
            }

            return View(result.Data);
        }
    }
}
