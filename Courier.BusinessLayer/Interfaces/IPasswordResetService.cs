using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IPasswordResetService
    {
        Task<ServiceResult<ForgotPasswordResponse>> RequestResetAsync(ForgotPasswordRequest request, string? ip = null);
        Task<ServiceResult> ResetAsync(ResetPasswordRequest request, string? ip = null);
    }
}
