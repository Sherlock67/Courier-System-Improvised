using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IProfileService
    {
        Task<ServiceResult<UserDto>> GetAsync(Guid userId);
        Task<ServiceResult<UserDto>> UpdateAsync(Guid userId, UpdateProfileRequest request, string? ip = null);
        Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, string? ip = null);
    }
}
