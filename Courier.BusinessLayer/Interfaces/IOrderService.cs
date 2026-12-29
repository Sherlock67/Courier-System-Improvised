using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;

namespace Courier.BusinessLayer.Services
{
    public interface IOrderService
    {
        /// <summary>Creates an order for the given customer, optionally attributed to a merchant.</summary>
        Task<ServiceResult<OrderDto>> CreateAsync(CreateOrderRequest request, Guid customerId, Guid? merchantId, string? ip = null);
        Task<IReadOnlyList<OrderDto>> GetForCustomerAsync(Guid customerId, int page = 1, int pageSize = 20);
        Task<IReadOnlyList<OrderDto>> GetForMerchantAsync(Guid merchantId, int page = 1, int pageSize = 20);
        /// <summary>Filtered parcel search for a merchant: by tracking/recipient text, category and status.</summary>
        Task<IReadOnlyList<OrderDto>> SearchForMerchantAsync(Guid merchantId, string? query, Guid? categoryId, string? status, int page = 1, int pageSize = 20);
        Task<ServiceResult<OrderDto>> GetByIdAsync(Guid orderId);
        Task<ServiceResult<OrderDto>> GetByTrackingNumberAsync(string trackingNumber);
        /// <summary>
        /// Moves the parcel to a new status and records a tracking checkpoint for it.
        /// <paramref name="location"/> is the hub/city the scan happened at, when known.
        /// </summary>
        Task<ServiceResult<OrderDto>> UpdateStatusAsync(Guid orderId, string status, string? ip = null,
                                                        Guid? actorId = null, string? location = null);

        /// <summary>
        /// Cancels an order that has not been collected yet (Pending or Confirmed).
        /// Pass <paramref name="ownerCustomerId"/> and/or <paramref name="ownerMerchantId"/> to scope the
        /// call to the caller's own parcels: a parcel outside that scope reads as "not found". Passing
        /// neither is the unscoped staff path.
        /// </summary>
        Task<ServiceResult<OrderDto>> CancelAsync(Guid orderId, Guid actorId, Guid? ownerCustomerId = null,
                                                  Guid? ownerMerchantId = null, string? reason = null, string? ip = null);

        /// <summary>
        /// Status change made by the merchant who shipped the parcel. Only the transitions listed by
        /// OrderService.GetMerchantTransitions are accepted; anything else is refused.
        /// </summary>
        Task<ServiceResult<OrderDto>> MerchantUpdateStatusAsync(Guid orderId, Guid merchantId, string status,
                                                                Guid actorId, string? location = null, string? ip = null);
    }
}
