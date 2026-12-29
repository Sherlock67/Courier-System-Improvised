using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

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
}
