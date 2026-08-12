using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.BusinessLayer.Services;
using Courier.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Courier.Web.Controllers
{
    /// <summary>Admin management of the parcel category list.</summary>
    [Authorize(Roles = "Admin")]
    public class ParcelCategoriesController : Controller
    {
        private readonly IParcelCategoryService _categoryService;

        public ParcelCategoriesController(IParcelCategoryService categoryService)
            => _categoryService = categoryService;

        private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

        [HttpGet]
        public async Task<IActionResult> Index()
            => View(new ParcelCategoryListViewModel { Categories = await _categoryService.GetAllAsync() });

        [HttpGet]
        public IActionResult Create() => View(new ParcelCategoryFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ParcelCategoryFormViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _categoryService.CreateAsync(new SaveParcelCategoryRequest
            {
                Name = model.Name,
                Description = model.Description,
                IsActive = model.IsActive,
                SlaDays = model.SlaDays
            }, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create category.");
                return View(model);
            }

            TempData["Success"] = $"Category '{model.Name}' created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var result = await _categoryService.GetByIdAsync(id);
            if (!result.Success || result.Data is null) return NotFound();

            var c = result.Data;
            return View(new ParcelCategoryFormViewModel
            {
                ParcelCategoryId = c.ParcelCategoryId,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                SlaDays = c.SlaDays
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, ParcelCategoryFormViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _categoryService.UpdateAsync(id, new SaveParcelCategoryRequest
            {
                Name = model.Name,
                Description = model.Description,
                IsActive = model.IsActive,
                SlaDays = model.SlaDays
            }, ClientIp);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not update category.");
                return View(model);
            }

            TempData["Success"] = $"Category '{model.Name}' updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _categoryService.DeleteAsync(id, ClientIp);
            TempData[result.Success ? "Success" : "Error"] =
                result.Success ? "Category deleted." : result.Error ?? "Could not delete category.";
            return RedirectToAction(nameof(Index));
        }
    }
}
