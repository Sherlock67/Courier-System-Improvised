using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Model;

namespace Courier.BusinessLayer.Services
{
    /// <summary>
    /// Pickup management: raising pickup requests, scheduling them, assigning a rider
    /// (delivery agent), confirming collection, and querying pickup history.
    /// </summary>
    public interface IPickupService
    {
        Task<ServiceResult<PickupDto>> CreateAsync(CreatePickupRequest request, Guid requestedByUserId, Guid? merchantId, IReadOnlyList<Guid>? orderIds = null, string? ip = null);

        /// <summary>A merchant's parcels that can still be attached to a pickup (not yet collected or linked).</summary>
        Task<IReadOnlyList<OrderDto>> GetLinkableOrdersForMerchantAsync(Guid merchantId);

        /// <summary>The parcels attached to a pickup.</summary>
        Task<IReadOnlyList<OrderDto>> GetLinkedParcelsAsync(Guid pickupId);

        Task<IReadOnlyList<PickupDto>> GetAllAsync(string? status = null, int page = 1, int pageSize = 20);
        Task<IReadOnlyList<PickupDto>> GetForMerchantAsync(Guid merchantId, string? status = null, int page = 1, int pageSize = 20);
        Task<IReadOnlyList<PickupDto>> GetForRiderAsync(Guid riderId, string? status = null, int page = 1, int pageSize = 20);

        Task<ServiceResult<PickupDto>> GetByIdAsync(Guid pickupId);

        Task<ServiceResult<PickupDto>> ScheduleAsync(Guid pickupId, SchedulePickupRequest request, Guid actorId, string? ip = null);
        Task<ServiceResult<PickupDto>> AssignRiderAsync(Guid pickupId, Guid riderId, Guid actorId, string? ip = null);
        Task<ServiceResult<PickupDto>> ConfirmAsync(Guid pickupId, string? notes, Guid actorId, string? ip = null);
        Task<ServiceResult<PickupDto>> CancelAsync(Guid pickupId, Guid actorId, string? ip = null);

        /// <summary>Active delivery agents available to be assigned a pickup.</summary>
        Task<IReadOnlyList<RiderOption>> GetRidersAsync();
    }
}
