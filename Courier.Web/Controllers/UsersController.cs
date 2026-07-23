using System.Security.Claims;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        private Guid ActorId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
            }
        }

        // ---- List ----

        [HttpGet]
        public async Task<IActionResult> Index(int? roleId, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            var users = await _userService.GetAllAsync(roleId, page, pageSize);

            return View(new AdminUserListViewModel
            {
                Users = users,
                RoleOptions = await BuildRoleOptionsAsync(includeAll: true),
                RoleId = roleId,
                Page = page,
                PageSize = pageSize,
                HasNextPage = users.Count == pageSize
            });
        }

        // ---- Create ----

        [HttpGet]
        public async Task<IActionResult> Create()
            => View(new AdminCreateUserViewModel { RoleOptions = await BuildRoleOptionsAsync() });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCreateUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.RoleOptions = await BuildRoleOptionsAsync();
                return View(model);
            }

            var result = await _userService.CreateAsync(new CreateUserRequest
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Username = model.Username,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                Password = model.Password,
                RoleId = model.RoleId,
                IsActive = model.IsActive
            }, ActorId, ClientIp);

            if (!result.Success || result.Data is null)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create user.");
                model.RoleOptions = await BuildRoleOptionsAsync();
                return View(model);
            }

            TempData["Success"] = $"User '{result.Data.Username}' created.";
            return RedirectToAction(nameof(Index));
        }

        // ---- Edit ----

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var result = await _userService.GetByIdAsync(id);
            if (!result.Success || result.Data is null)
                return NotFound();

            var d = result.Data;
            return View(new AdminEditUserViewModel
            {
                UserId = d.UserId,
                Username = d.Username,
                Email = d.Email,
                FirstName = d.FirstName,
                LastName = d.LastName,
                PhoneNumber = d.PhoneNumber,
                RoleId = d.RoleId,
                IsActive = d.IsActive,
                RoleOptions = await BuildRoleOptionsAsync()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminEditUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.RoleOptions = await BuildRoleOptionsAsync();
                return View(model);
            }

            var result = await _userService.UpdateAsync(model.UserId, new UpdateUserRequest
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                PhoneNumber = model.PhoneNumber,
                RoleId = model.RoleId,
                IsActive = model.IsActive
            }, ActorId, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not update user.");
                model.RoleOptions = await BuildRoleOptionsAsync();
                return View(model);
            }

            TempData["Success"] = "User updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---- Activate / Deactivate ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(Guid id)
        {
            var result = await _userService.SetActiveAsync(id, true, ActorId, ClientIp);
            SetStatusMessage(result, "User activated.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            var result = await _userService.SetActiveAsync(id, false, ActorId, ClientIp);
            SetStatusMessage(result, "User deactivated.");
            return RedirectToAction(nameof(Index));
        }

        // ---- Delete ----

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _userService.DeleteAsync(id, ActorId, ClientIp);
            if (result.Success)
                TempData["Success"] = "User deleted.";
            else
                TempData["Error"] = result.Error ?? "Could not delete user.";
            return RedirectToAction(nameof(Index));
        }

        // ---- Helpers ----

        private void SetStatusMessage(Courier.BusinessLayer.Common.ServiceResult result, string success)
        {
            if (result.Success)
                TempData["Success"] = success;
            else
                TempData["Error"] = result.Error ?? "Action failed.";
        }

        private async Task<IEnumerable<SelectListItem>> BuildRoleOptionsAsync(bool includeAll = false)
        {
            var roles = await _userService.GetRolesAsync();
            var items = new List<SelectListItem>();
            if (includeAll)
                items.Add(new SelectListItem("All roles", ""));

            items.AddRange(roles.Select(r => new SelectListItem(r.Name, r.RoleId.ToString())));
            return items;
        }
    }
}
