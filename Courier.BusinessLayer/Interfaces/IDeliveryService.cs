using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Model;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Delivery management: assigning a delivery agent, planning an agent's route,
    /// OTP verification, capturing signature / proof-of-delivery, confirming full or
    /// partial deliveries, recording failed attempts, and scheduling reattempts.
    /// </summary>
    public interface IDeliveryService
    {
        Task<IReadOnlyList<OrderDto>> GetForAdminAsync(string? status, Guid? agentId, DateTime? routeDate, bool? assigned, bool lateOnly = false, int page = 1, int pageSize = 20);
        Task<IReadOnlyList<OrderDto>> GetForAgentAsync(Guid agentId, DateTime? routeDate = null);
        Task<ServiceResult<OrderDto>> GetByIdAsync(Guid orderId);
        Task<IReadOnlyList<DeliveryAttemptDto>> GetAttemptsAsync(Guid orderId);
        Task<IReadOnlyList<AgentOption>> GetAgentsAsync();

        Task<ServiceResult<OrderDto>> AssignAgentAsync(Guid orderId, Guid agentId, Guid actorId, string? ip = null);
        Task<ServiceResult<int>> BulkAssignAsync(IReadOnlyList<Guid> orderIds, Guid agentId, Guid actorId, string? ip = null);
        Task<ServiceResult<int>> PlanRouteAsync(Guid agentId, DateTime routeDate, IReadOnlyList<Guid> orderedOrderIds, Guid actorId, string? ip = null);

        /// <summary>Generates and "sends" a delivery OTP; returns the code (shown in demo mode).</summary>
        Task<ServiceResult<string>> SendOtpAsync(Guid orderId, Guid actorId, string? ip = null);
        Task<ServiceResult<OrderDto>> VerifyOtpAsync(Guid orderId, string code, Guid actorId, string? ip = null);

        Task<ServiceResult<OrderDto>> ConfirmDeliveryAsync(Guid orderId, ConfirmDeliveryRequest request, string? signaturePath, Guid actorId, string? ip = null);
        Task<ServiceResult<OrderDto>> FailDeliveryAsync(Guid orderId, FailDeliveryRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<OrderDto>> ScheduleReattemptAsync(Guid orderId, DateTime reattemptDate, Guid actorId, string? ip = null);

        IReadOnlyList<FailureReasonOption> GetFailureReasons();
    }
}
