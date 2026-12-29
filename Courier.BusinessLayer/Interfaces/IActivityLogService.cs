using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IActivityLogService
    {
        Task LogAsync(string action, Guid? userId, string? details = null, string? ipAddress = null);
        Task<IReadOnlyList<ActivityLogDto>> GetAsync(Guid? userId = null, int page = 1, int pageSize = 50);
    }
}
