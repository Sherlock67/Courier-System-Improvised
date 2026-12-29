using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IAuthService
    {
        Task<ServiceResult<AuthResponse>> RegisterAsync(RegisterRequest request, string? ip = null);
        Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, string? ip = null);
        Task<ServiceResult<AuthResponse>> RefreshAsync(string refreshToken, string? ip = null);
        Task<ServiceResult> LogoutAsync(string refreshToken, Guid userId, string? ip = null);
    }
}
