using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Model;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Return-to-origin (RTO) management: raising a return for an undeliverable/refused
    /// parcel, an admin approving or rejecting it, optionally assigning an agent to carry
    /// it back, and completing the return (parcel back with the sender).
    /// </summary>
    public interface IReturnService
    {
        Task<IReadOnlyList<ParcelReturnDto>> GetAllAsync(string? status = null, Guid? assignedAgentId = null, int page = 1, int pageSize = 20);
        Task<ServiceResult<ParcelReturnDto>> GetByIdAsync(Guid returnId);
        Task<ParcelReturnDto?> GetActiveForOrderAsync(Guid orderId);

        Task<ServiceResult<ParcelReturnDto>> RequestAsync(Guid orderId, CreateReturnRequest request, Guid actorId, string? ip = null);
        /// <summary>The most recent return raised for an order, whatever its outcome.</summary>
        Task<ParcelReturnDto?> GetLatestForOrderAsync(Guid orderId);

        /// <summary>
        /// A customer asks to send back a parcel they have received. Unlike <see cref="RequestAsync"/>
        /// (which is for parcels still on the road) this applies to delivered parcels, within
        /// <see cref="ReturnService.CustomerReturnWindowDays"/> days of delivery.
        /// </summary>
        Task<ServiceResult<ParcelReturnDto>> RequestForCustomerAsync(Guid orderId, Guid customerId, CreateReturnRequest request, string? ip = null);

        /// <summary>The reasons a customer may choose from when returning a delivered parcel.</summary>
        IReadOnlyList<ReturnReasonOption> GetCustomerReasons();

        Task<ServiceResult<ParcelReturnDto>> ApproveAsync(Guid returnId, Guid? agentId, Guid actorId, string? ip = null);
        Task<ServiceResult<ParcelReturnDto>> RejectAsync(Guid returnId, string? notes, Guid actorId, string? ip = null);
        Task<ServiceResult<ParcelReturnDto>> CompleteAsync(Guid returnId, string? notes, Guid actorId, string? ip = null);

        IReadOnlyList<ReturnReasonOption> GetReasons();
    }
}
