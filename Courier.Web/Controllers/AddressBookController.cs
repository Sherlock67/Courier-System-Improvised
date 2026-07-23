using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    [Authorize]
    public class AddressBookController : Controller
    {
        private readonly ICustomerService _customerService;

        public AddressBookController(ICustomerService customerService)
        {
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
        public async Task<IActionResult> Index()
            => View(await _customerService.GetAddressesAsync(CurrentUserId));

        [HttpGet]
        public IActionResult Create() => View(new AddressFormViewModel { Country = "Bangladesh" });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AddressFormViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _customerService.AddAddressAsync(CurrentUserId, ToRequest(model), ClientIp);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not save address.");
                return View(model);
            }

            TempData["Success"] = "Address added.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var result = await _customerService.GetAddressAsync(CurrentUserId, id);
            if (!result.Success || result.Data is null) return NotFound();

            var a = result.Data;
            return View(new AddressFormViewModel
            {
                CustomerAddressId = a.CustomerAddressId,
                Label = a.Label,
                ContactName = a.ContactName,
                ContactPhone = a.ContactPhone,
                AddressLine1 = a.AddressLine1,
                AddressLine2 = a.AddressLine2,
                City = a.City,
                State = a.State,
                PostalCode = a.PostalCode,
                Country = a.Country,
                IsDefault = a.IsDefault
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AddressFormViewModel model)
        {
            if (model.CustomerAddressId is not Guid id) return NotFound();
            if (!ModelState.IsValid) return View(model);

            var result = await _customerService.UpdateAddressAsync(CurrentUserId, id, ToRequest(model), ClientIp);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not update address.");
                return View(model);
            }

            TempData["Success"] = "Address updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(Guid id)
        {
            await _customerService.SetDefaultAddressAsync(CurrentUserId, id, ClientIp);
            TempData["Success"] = "Default address updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _customerService.DeleteAddressAsync(CurrentUserId, id, ClientIp);
            TempData[result.Success ? "Success" : "Error"] = result.Success ? "Address deleted." : result.Error;
            return RedirectToAction(nameof(Index));
        }

        private static SaveAddressRequest ToRequest(AddressFormViewModel m) => new()
        {
            Label = m.Label,
            ContactName = m.ContactName,
            ContactPhone = m.ContactPhone,
            AddressLine1 = m.AddressLine1,
            AddressLine2 = m.AddressLine2,
            City = m.City,
            State = m.State,
            PostalCode = m.PostalCode,
            Country = m.Country,
            IsDefault = m.IsDefault
        };
    }
}
