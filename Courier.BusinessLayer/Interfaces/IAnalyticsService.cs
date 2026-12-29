using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IAnalyticsService
    {
        Task<AdminDashboardDto> GetAdminDashboardAsync();
        Task<CustomerDashboardDto> GetCustomerDashboardAsync(Guid customerId);
        Task<MerchantDashboardDto> GetMerchantDashboardAsync(Guid merchantId);
    }
}
