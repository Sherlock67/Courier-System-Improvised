using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Model;

namespace Courier.BusinessLayer.Services
{
    public interface ITrackingService
    {
        /// <summary>
        /// Looks a parcel up by its tracking number. When <paramref name="customerId"/> is
        /// supplied the parcel must belong to that customer, so one customer can never read
        /// another's shipment by guessing a number.
        /// </summary>
        Task<ServiceResult<TrackingResultDto>> TrackAsync(string trackingNumber, Guid? customerId = null);

        /// <summary>Same view as <see cref="TrackAsync"/>, addressed by order id.</summary>
        Task<ServiceResult<TrackingResultDto>> TrackByOrderIdAsync(Guid orderId, Guid? customerId = null);

        /// <summary>The customer's finished parcels (delivered, returned or cancelled), newest first.</summary>
        Task<DeliveryHistoryDto> GetDeliveryHistoryAsync(Guid customerId, int page = 1, int pageSize = 20);

        /// <summary>The customer's parcels that are still on the road, newest first.</summary>
        Task<IReadOnlyList<OrderDto>> GetActiveParcelsAsync(Guid customerId, int take = 5);

        /// <summary>Appends a checkpoint to a parcel's history and saves it.</summary>
        Task AddEventAsync(Guid orderId, OrderStatus status, string? location = null,
                           string? description = null, Guid? actorId = null, DateTime? occurredAtUtc = null);
    }
}
