using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IMerchantService
    {
        Task<ServiceResult<MerchantDto>> RegisterAsync(MerchantRegisterRequest request, string? ip = null);
        Task<ServiceResult<MerchantDto>> GetByUserIdAsync(Guid userId);
        Task<ServiceResult<MerchantDto>> GetByIdAsync(Guid merchantId);
        Task<ServiceResult<MerchantDto>> UpdateAsync(Guid userId, UpdateMerchantRequest request, string? ip = null);
        Task<IReadOnlyList<MerchantDto>> ListAsync(string? search = null, int page = 1, int pageSize = 20);
    }
}
