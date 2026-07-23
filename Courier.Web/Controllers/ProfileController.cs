using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly IProfileService _profileService;

        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        private Guid? CurrentUserId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(raw, out var id) ? id : null;
            }
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (CurrentUserId is not Guid userId) return Challenge();

            var result = await _profileService.GetAsync(userId);
            if (!result.Success || result.Data is null)
                return NotFound();

            return View(ToProfileViewModel(result.Data));
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            if (CurrentUserId is not Guid userId) return Challenge();

            var result = await _profileService.GetAsync(userId);
            if (!result.Success || result.Data is null)
                return NotFound();

            var d = result.Data;
            return View(new EditProfileViewModel
            {
                FirstName = d.FirstName,
                LastName = d.LastName,
                PhoneNumber = d.PhoneNumber
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileViewModel model)
        {
            if (CurrentUserId is not Guid userId) return Challenge();
            if (!ModelState.IsValid) return View(model);

            var result = await _profileService.UpdateAsync(userId, new UpdateProfileRequest
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                PhoneNumber = model.PhoneNumber
            }, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Update failed.");
                return View(model);
            }

            TempData["Success"] = "Your profile has been updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (CurrentUserId is not Guid userId) return Challenge();
            if (!ModelState.IsValid) return View(model);

            var result = await _profileService.ChangePasswordAsync(userId, new ChangePasswordRequest
            {
                CurrentPassword = model.CurrentPassword,
                NewPassword = model.NewPassword
            }, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Password change failed.");
                return View(model);
            }

            TempData["Success"] = "Your password has been changed.";
            return RedirectToAction(nameof(Index));
        }

        private static ProfileViewModel ToProfileViewModel(UserDto d) => new()
        {
            FirstName = d.FirstName,
            LastName = d.LastName,
            Username = d.Username,
            Email = d.Email,
            PhoneNumber = d.PhoneNumber,
            Role = d.Role,
            IsActive = d.IsActive,
            CreatedAtUtc = d.CreatedAtUtc
        };
    }
}
