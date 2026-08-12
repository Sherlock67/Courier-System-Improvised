using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IParcelCategoryService
    {
        Task<IReadOnlyList<ParcelCategoryDto>> GetAllAsync(bool activeOnly = false);
        Task<ServiceResult<ParcelCategoryDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<ParcelCategoryDto>> CreateAsync(SaveParcelCategoryRequest request, string? ip = null);
        Task<ServiceResult<ParcelCategoryDto>> UpdateAsync(Guid id, SaveParcelCategoryRequest request, string? ip = null);
        Task<ServiceResult> DeleteAsync(Guid id, string? ip = null);
    }

    public class ParcelCategoryService : IParcelCategoryService
    {
        private readonly ApplicationDbContext _db;
        private readonly IActivityLogService _activityLog;

        public ParcelCategoryService(ApplicationDbContext db, IActivityLogService activityLog)
        {
            _db = db;
            _activityLog = activityLog;
        }

        public async Task<IReadOnlyList<ParcelCategoryDto>> GetAllAsync(bool activeOnly = false)
        {
            var query = _db.ParcelCategories.Include(c => c.Orders).AsNoTracking().AsQueryable();
            if (activeOnly) query = query.Where(c => c.IsActive);

            var categories = await query.OrderBy(c => c.Name).ToListAsync();
            return categories.Select(c => c.ToDto()).ToList();
        }

        public async Task<ServiceResult<ParcelCategoryDto>> GetByIdAsync(Guid id)
        {
            var category = await _db.ParcelCategories.Include(c => c.Orders)
                .AsNoTracking().FirstOrDefaultAsync(c => c.ParcelCategoryId == id);
            return category is null
                ? ServiceResult<ParcelCategoryDto>.Fail("Category not found.", ErrorType.NotFound)
                : ServiceResult<ParcelCategoryDto>.Ok(category.ToDto());
        }

        public async Task<ServiceResult<ParcelCategoryDto>> CreateAsync(SaveParcelCategoryRequest request, string? ip = null)
        {
            var name = request.Name.Trim();
            if (await _db.ParcelCategories.AnyAsync(c => c.Name == name))
                return ServiceResult<ParcelCategoryDto>.Fail("A category with that name already exists.", ErrorType.Conflict);

            var now = DateTime.UtcNow;
            var category = new ParcelCategory
            {
                ParcelCategoryId = Guid.NewGuid(),
                Name = name,
                Description = request.Description?.Trim(),
                IsActive = request.IsActive,
                SlaDays = request.SlaDays < 1 ? 3 : request.SlaDays,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.ParcelCategories.Add(category);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ParcelCategoryCreated", null, $"Category '{name}' created.", ip);

            return ServiceResult<ParcelCategoryDto>.Ok(category.ToDto());
        }

        public async Task<ServiceResult<ParcelCategoryDto>> UpdateAsync(Guid id, SaveParcelCategoryRequest request, string? ip = null)
        {
            var category = await _db.ParcelCategories.FirstOrDefaultAsync(c => c.ParcelCategoryId == id);
            if (category is null)
                return ServiceResult<ParcelCategoryDto>.Fail("Category not found.", ErrorType.NotFound);

            var name = request.Name.Trim();
            if (await _db.ParcelCategories.AnyAsync(c => c.Name == name && c.ParcelCategoryId != id))
                return ServiceResult<ParcelCategoryDto>.Fail("A category with that name already exists.", ErrorType.Conflict);

            category.Name = name;
            category.Description = request.Description?.Trim();
            category.IsActive = request.IsActive;
            category.SlaDays = request.SlaDays < 1 ? 3 : request.SlaDays;
            category.UpdatedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ParcelCategoryUpdated", null, $"Category '{name}' updated.", ip);

            return ServiceResult<ParcelCategoryDto>.Ok(category.ToDto());
        }

        public async Task<ServiceResult> DeleteAsync(Guid id, string? ip = null)
        {
            var category = await _db.ParcelCategories.FirstOrDefaultAsync(c => c.ParcelCategoryId == id);
            if (category is null)
                return ServiceResult.Fail("Category not found.", ErrorType.NotFound);

            // Parcels keep working when a category is removed (FK is SetNull), so a hard
            // delete is safe; deactivate instead if you want to preserve history.
            _db.ParcelCategories.Remove(category);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("ParcelCategoryDeleted", null, $"Category '{category.Name}' deleted.", ip);

            return ServiceResult.Ok();
        }
    }
}
