using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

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

    /// <summary>
    /// Reads the append-only <see cref="TrackingEvent"/> history into the customer-facing
    /// tracking view: a milestone progress bar, the full checkpoint timeline, the parcel's
    /// current location, its estimated delivery date and the customer's delivery history.
    /// </summary>
    public class TrackingService : ITrackingService
    {
        /// <summary>How long a booked parcel is expected to take, door to door.</summary>
        private const int DefaultTransitDays = 3;

        /// <summary>The happy-path journey, in order. Cancelled/Returned sit outside it.</summary>
        private static readonly OrderStatus[] Journey =
        {
            OrderStatus.Pending,
            OrderStatus.Confirmed,
            OrderStatus.PickedUp,
            OrderStatus.InTransit,
            OrderStatus.Delivered
        };

        private readonly ApplicationDbContext _db;

        public TrackingService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <summary>Estimated delivery date for a parcel booked at the given time (default SLA).</summary>
        public static DateTime EstimateDeliveryUtc(DateTime bookedAtUtc)
            => EstimateDeliveryUtc(bookedAtUtc, DefaultTransitDays);

        /// <summary>Estimated delivery date using an explicit SLA target in days.</summary>
        public static DateTime EstimateDeliveryUtc(DateTime bookedAtUtc, int slaDays)
            => bookedAtUtc.Date.AddDays(slaDays <= 0 ? DefaultTransitDays : slaDays).AddHours(18);

        /// <summary>Default customer-facing wording for a checkpoint.</summary>
        public static string DescribeStatus(OrderStatus status) => status switch
        {
            OrderStatus.Pending => "Order placed. We've received your booking and it's awaiting confirmation.",
            OrderStatus.Confirmed => "Order confirmed. The parcel is scheduled for pickup.",
            OrderStatus.PickedUp => "Parcel picked up by our courier.",
            OrderStatus.InTransit => "Parcel is in transit to the delivery address.",
            OrderStatus.Delivered => "Parcel delivered to the recipient.",
            OrderStatus.Cancelled => "Order cancelled.",
            OrderStatus.Returned => "Parcel returned to sender.",
            _ => status.ToString()
        };

        /// <summary>Short label for a status, e.g. "In transit".</summary>
        public static string LabelFor(OrderStatus status) => status switch
        {
            OrderStatus.Pending => "Order placed",
            OrderStatus.Confirmed => "Confirmed",
            OrderStatus.PickedUp => "Picked up",
            OrderStatus.InTransit => "In transit",
            OrderStatus.Delivered => "Delivered",
            OrderStatus.Cancelled => "Cancelled",
            OrderStatus.Returned => "Returned",
            _ => status.ToString()
        };

        public async Task<ServiceResult<TrackingResultDto>> TrackAsync(string trackingNumber, Guid? customerId = null)
        {
            var tn = (trackingNumber ?? string.Empty).Trim();
            if (tn.Length == 0)
                return ServiceResult<TrackingResultDto>.Fail("Enter a tracking number.", ErrorType.Validation);

            var order = await BaseQuery().FirstOrDefaultAsync(o => o.TrackingNumber == tn);
            return BuildResult(order, customerId);
        }

        public async Task<ServiceResult<TrackingResultDto>> TrackByOrderIdAsync(Guid orderId, Guid? customerId = null)
        {
            var order = await BaseQuery().FirstOrDefaultAsync(o => o.OrderId == orderId);
            return BuildResult(order, customerId);
        }

        public async Task<DeliveryHistoryDto> GetDeliveryHistoryAsync(Guid customerId, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var closed = new[] { OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Returned };

            var mine = _db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);

            var deliveredCount = await mine.CountAsync(o => o.Status == OrderStatus.Delivered);
            var returnedCount = await mine.CountAsync(o => o.Status == OrderStatus.Returned);
            var cancelledCount = await mine.CountAsync(o => o.Status == OrderStatus.Cancelled);
            var inProgressCount = await mine.CountAsync(o => !closed.Contains(o.Status));

            var orders = await _db.Orders
                .Include(o => o.Merchant)
                .Include(o => o.TrackingEvents)
                .AsNoTracking()
                .Where(o => o.CustomerId == customerId && closed.Contains(o.Status))
                // Finished parcels read best by when they finished; fall back to booking date.
                .OrderByDescending(o => o.DeliveredAtUtc ?? o.UpdatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var items = orders.Select(ToHistoryItem).ToList();

            // Averages are over the whole delivered history, not just this page.
            var deliveredAll = await mine
                .Where(o => o.Status == OrderStatus.Delivered && o.DeliveredAtUtc != null)
                .Select(o => new { o.CreatedAtUtc, o.DeliveredAtUtc, o.EstimatedDeliveryUtc })
                .ToListAsync();

            double? averageTransit = deliveredAll.Count == 0
                ? null
                : Math.Round(deliveredAll.Average(d => (d.DeliveredAtUtc!.Value - d.CreatedAtUtc).TotalDays), 1);

            var withEstimate = deliveredAll.Where(d => d.EstimatedDeliveryUtc.HasValue).ToList();
            int? onTimePercent = withEstimate.Count == 0
                ? null
                : (int)Math.Round(withEstimate.Count(d => d.DeliveredAtUtc!.Value <= d.EstimatedDeliveryUtc!.Value)
                                  * 100.0 / withEstimate.Count);

            return new DeliveryHistoryDto
            {
                Items = items,
                Page = page,
                HasNextPage = items.Count == pageSize,
                DeliveredCount = deliveredCount,
                ReturnedCount = returnedCount,
                CancelledCount = cancelledCount,
                InProgressCount = inProgressCount,
                AverageTransitDays = averageTransit,
                OnTimePercent = onTimePercent
            };
        }

        public async Task<IReadOnlyList<OrderDto>> GetActiveParcelsAsync(Guid customerId, int take = 5)
        {
            if (take is < 1 or > 50) take = 5;
            var closed = new[] { OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Returned };

            var orders = await _db.Orders
                .Include(o => o.Merchant).Include(o => o.ParcelCategory)
                .AsNoTracking()
                .Where(o => o.CustomerId == customerId && !closed.Contains(o.Status))
                .OrderByDescending(o => o.CreatedAtUtc)
                .Take(take)
                .ToListAsync();

            return orders.Select(o => o.ToDto()).ToList();
        }

        public async Task AddEventAsync(Guid orderId, OrderStatus status, string? location = null,
                                        string? description = null, Guid? actorId = null, DateTime? occurredAtUtc = null)
        {
            _db.TrackingEvents.Add(new TrackingEvent
            {
                TrackingEventId = Guid.NewGuid(),
                OrderId = orderId,
                Status = status,
                Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? DescribeStatus(status) : description.Trim(),
                OccurredAtUtc = occurredAtUtc ?? DateTime.UtcNow,
                RecordedByUserId = actorId
            });

            await _db.SaveChangesAsync();
        }

        // ---------- internals ----------

        private IQueryable<Order> BaseQuery() => _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Merchant)
            .Include(o => o.ParcelCategory)
            .Include(o => o.Documents)
            .Include(o => o.TrackingEvents)
            .AsNoTracking();

        /// <summary>
        /// Turns an order plus its checkpoint history into the tracking view model.
        /// A parcel that isn't the caller's reads as "not found" rather than "forbidden",
        /// so the lookup can't be used to probe which tracking numbers exist.
        /// </summary>
        private ServiceResult<TrackingResultDto> BuildResult(Order? order, Guid? customerId)
        {
            if (order is null || (customerId.HasValue && order.CustomerId != customerId.Value))
                return ServiceResult<TrackingResultDto>.Fail(
                    "No parcel found with that tracking number.", ErrorType.NotFound);

            var events = order.TrackingEvents.OrderBy(e => e.OccurredAtUtc).ToList();

            // Older parcels created before tracking existed still get a sensible first
            // checkpoint so the timeline is never blank.
            if (events.Count == 0)
            {
                events.Add(new TrackingEvent
                {
                    TrackingEventId = Guid.Empty,
                    OrderId = order.OrderId,
                    Status = order.Status,
                    Description = DescribeStatus(order.Status),
                    OccurredAtUtc = order.CreatedAtUtc
                });
            }

            var latest = events[^1];
            var currentIndex = Array.IndexOf(Journey, order.Status);
            var isDelivered = order.Status == OrderStatus.Delivered;
            var isClosed = isDelivered || order.Status is OrderStatus.Cancelled or OrderStatus.Returned;

            var steps = BuildSteps(order, events, currentIndex);

            var progress = order.Status switch
            {
                OrderStatus.Delivered => 100,
                OrderStatus.Cancelled or OrderStatus.Returned => 100,
                _ when currentIndex > 0 => (int)Math.Round(currentIndex * 100.0 / (Journey.Length - 1)),
                _ => 5 // "just booked" still shows a sliver of progress
            };

            var deliveredAt = order.DeliveredAtUtc
                ?? (isDelivered ? events.LastOrDefault(e => e.Status == OrderStatus.Delivered)?.OccurredAtUtc : null);

            var isLate = !isClosed
                         && order.EstimatedDeliveryUtc.HasValue
                         && order.EstimatedDeliveryUtc.Value < DateTime.UtcNow;

            return ServiceResult<TrackingResultDto>.Ok(new TrackingResultDto
            {
                Parcel = order.ToDto(),
                Timeline = events.OrderByDescending(e => e.OccurredAtUtc).Select(ToEventDto).ToList(),
                Steps = steps,
                CurrentLocation = events.LastOrDefault(e => !string.IsNullOrWhiteSpace(e.Location))?.Location,
                LastUpdatedUtc = latest.OccurredAtUtc,
                EstimatedDeliveryUtc = order.EstimatedDeliveryUtc,
                DeliveredAtUtc = deliveredAt,
                ProgressPercent = progress,
                Headline = BuildHeadline(order, deliveredAt, isLate),
                IsDelivered = isDelivered,
                IsClosed = isClosed,
                IsLate = isLate,
                TransitDays = deliveredAt.HasValue
                    ? (int)Math.Round((deliveredAt.Value - order.CreatedAtUtc).TotalDays)
                    : null
            });
        }

        private static List<TrackingStepDto> BuildSteps(Order order, List<TrackingEvent> events, int currentIndex)
        {
            var steps = new List<TrackingStepDto>();

            for (var i = 0; i < Journey.Length; i++)
            {
                var status = Journey[i];
                var hit = events.FirstOrDefault(e => e.Status == status);
                // Reached either because a checkpoint recorded it, or because the parcel
                // has since moved past it (a scan may have been skipped).
                var reached = hit is not null || (currentIndex >= 0 && i <= currentIndex);

                steps.Add(new TrackingStepDto
                {
                    Status = status.ToString(),
                    Label = LabelFor(status),
                    Caption = CaptionFor(status),
                    IsReached = reached,
                    IsCurrent = currentIndex == i,
                    ReachedAtUtc = hit?.OccurredAtUtc ?? (status == OrderStatus.Pending ? order.CreatedAtUtc : null),
                    Location = hit?.Location
                });
            }

            // Cancelled / returned parcels leave the happy path — show where they ended up.
            if (order.Status is OrderStatus.Cancelled or OrderStatus.Returned)
            {
                var hit = events.LastOrDefault(e => e.Status == order.Status);
                steps.Add(new TrackingStepDto
                {
                    Status = order.Status.ToString(),
                    Label = LabelFor(order.Status),
                    Caption = CaptionFor(order.Status),
                    IsReached = true,
                    IsCurrent = true,
                    ReachedAtUtc = hit?.OccurredAtUtc ?? order.UpdatedAtUtc,
                    Location = hit?.Location
                });
            }

            return steps;
        }

        private static string CaptionFor(OrderStatus status) => status switch
        {
            OrderStatus.Pending => "Booking received",
            OrderStatus.Confirmed => "Ready for pickup",
            OrderStatus.PickedUp => "Collected by courier",
            OrderStatus.InTransit => "On the way",
            OrderStatus.Delivered => "Handed to recipient",
            OrderStatus.Cancelled => "Order cancelled",
            OrderStatus.Returned => "Sent back to sender",
            _ => string.Empty
        };

        private static string BuildHeadline(Order order, DateTime? deliveredAt, bool isLate) => order.Status switch
        {
            OrderStatus.Delivered => deliveredAt.HasValue
                ? $"Delivered on {deliveredAt.Value:dd MMM yyyy}"
                : "Delivered",
            OrderStatus.Cancelled => "This parcel was cancelled",
            OrderStatus.Returned => "This parcel was returned to the sender",
            _ when isLate && order.EstimatedDeliveryUtc.HasValue =>
                $"Running late — was estimated for {order.EstimatedDeliveryUtc.Value:dd MMM yyyy}",
            _ when order.EstimatedDeliveryUtc.HasValue =>
                $"Estimated delivery by {order.EstimatedDeliveryUtc.Value:dd MMM yyyy}",
            _ => "On its way"
        };

        private static TrackingEventDto ToEventDto(TrackingEvent e) => new()
        {
            TrackingEventId = e.TrackingEventId,
            OrderId = e.OrderId,
            Status = e.Status.ToString(),
            StatusLabel = LabelFor(e.Status),
            Location = e.Location,
            Description = e.Description,
            OccurredAtUtc = e.OccurredAtUtc
        };

        private static DeliveryHistoryItemDto ToHistoryItem(Order o)
        {
            var last = o.TrackingEvents
                .OrderBy(e => e.OccurredAtUtc)
                .LastOrDefault(e => !string.IsNullOrWhiteSpace(e.Location));

            return new DeliveryHistoryItemDto
            {
                OrderId = o.OrderId,
                OrderNumber = o.OrderNumber,
                TrackingNumber = o.TrackingNumber,
                RecipientName = o.RecipientName,
                DeliveryAddress = o.DeliveryAddress,
                ItemDescription = o.ItemDescription,
                MerchantName = o.Merchant?.BusinessName,
                Status = o.Status.ToString(),
                Amount = o.Amount,
                CodAmount = o.CodAmount,
                CreatedAtUtc = o.CreatedAtUtc,
                DeliveredAtUtc = o.DeliveredAtUtc,
                EstimatedDeliveryUtc = o.EstimatedDeliveryUtc,
                LastLocation = last?.Location,
                TransitDays = o.DeliveredAtUtc.HasValue
                    ? (int)Math.Round((o.DeliveredAtUtc.Value - o.CreatedAtUtc).TotalDays)
                    : null,
                DeliveredOnTime = o.DeliveredAtUtc.HasValue && o.EstimatedDeliveryUtc.HasValue
                    ? o.DeliveredAtUtc.Value <= o.EstimatedDeliveryUtc.Value
                    : null
            };
        }
    }
}
