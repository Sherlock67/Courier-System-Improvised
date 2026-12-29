using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IUserService
    {
        Task<IReadOnlyList<RoleDto>> GetRolesAsync();
        Task<IReadOnlyList<UserDto>> GetAllAsync(int? roleId = null, int page = 1, int pageSize = 50);
        Task<ServiceResult<UserDto>> GetByIdAsync(Guid id);
        Task<ServiceResult<UserDto>> CreateAsync(CreateUserRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<UserDto>> UpdateAsync(Guid id, UpdateUserRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<UserDto>> ChangeRoleAsync(Guid id, int roleId, Guid actorId, string? ip = null);
        Task<ServiceResult<UserDto>> SetActiveAsync(Guid id, bool isActive, Guid actorId, string? ip = null);
        Task<ServiceResult> DeleteAsync(Guid id, Guid actorId, string? ip = null);
    }
}
