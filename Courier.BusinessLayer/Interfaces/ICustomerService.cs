using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface ICustomerService
    {
        Task<ServiceResult<UserDto>> RegisterAsync(CustomerRegisterRequest request, string? ip = null);
        Task<IReadOnlyList<CustomerListItemDto>> SearchAsync(string? query = null, int page = 1, int pageSize = 20);
        Task<ServiceResult<UserDto>> GetByIdAsync(Guid userId);

        // Address book
        Task<IReadOnlyList<AddressDto>> GetAddressesAsync(Guid userId);
        Task<ServiceResult<AddressDto>> GetAddressAsync(Guid userId, Guid addressId);
        Task<ServiceResult<AddressDto>> AddAddressAsync(Guid userId, SaveAddressRequest request, string? ip = null);
        Task<ServiceResult<AddressDto>> UpdateAddressAsync(Guid userId, Guid addressId, SaveAddressRequest request, string? ip = null);
        Task<ServiceResult> DeleteAddressAsync(Guid userId, Guid addressId, string? ip = null);
        Task<ServiceResult> SetDefaultAddressAsync(Guid userId, Guid addressId, string? ip = null);
    }
}
