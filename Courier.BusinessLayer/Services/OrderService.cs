using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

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
    }

    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _db;
        private readonly IActivityLogService _activityLog;
        private readonly ITrackingService _tracking;

        public OrderService(ApplicationDbContext db, IActivityLogService activityLog, ITrackingService tracking)
        {
            _db = db;
            _activityLog = activityLog;
            _tracking = tracking;
        }

        public async Task<ServiceResult<OrderDto>> CreateAsync(CreateOrderRequest request, Guid customerId, Guid? merchantId, string? ip = null)
        {
            if (!await _db.Users.AnyAsync(u => u.UserId == customerId))
                return ServiceResult<OrderDto>.Fail("Customer not found.", ErrorType.Validation);

            if (merchantId.HasValue && !await _db.Merchants.AnyAsync(m => m.MerchantId == merchantId.Value))
                return ServiceResult<OrderDto>.Fail("Merchant not found.", ErrorType.Validation);

            var category = request.ParcelCategoryId.HasValue
                ? await _db.ParcelCategories.FirstOrDefaultAsync(c => c.ParcelCategoryId == request.ParcelCategoryId.Value)
                : null;
            if (request.ParcelCategoryId.HasValue && category is null)
                return ServiceResult<OrderDto>.Fail("Parcel category not found.", ErrorType.Validation);

            var now = DateTime.UtcNow;
            var order = new Order
            {
                OrderId = Guid.NewGuid(),
                OrderNumber = await GenerateOrderNumberAsync(),
                TrackingNumber = await GenerateTrackingNumberAsync(),
                CustomerId = customerId,
                MerchantId = merchantId,
                RecipientName = request.RecipientName.Trim(),
                RecipientPhone = request.RecipientPhone?.Trim() ?? string.Empty,
                DeliveryAddress = request.DeliveryAddress.Trim(),
                ItemDescription = request.ItemDescription?.Trim(),
                ParcelCategoryId = request.ParcelCategoryId,
                WeightKg = request.WeightKg,
                LengthCm = request.LengthCm,
                WidthCm = request.WidthCm,
                HeightCm = request.HeightCm,
                DeliveryInstructions = request.DeliveryInstructions?.Trim(),
                Amount = request.Amount,
                CodAmount = request.CodAmount,
                Status = OrderStatus.Pending,
                EstimatedDeliveryUtc = TrackingService.EstimateDeliveryUtc(now, category?.SlaDays ?? 0),
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("OrderCreated", merchantId.HasValue ? null : customerId,
                $"Order {order.OrderNumber} created (tracking {order.TrackingNumber}).", ip);

            // Open the parcel's tracking history so the customer sees a timeline immediately.
            await _tracking.AddEventAsync(order.OrderId, OrderStatus.Pending,
                occurredAtUtc: now, actorId: merchantId.HasValue ? null : customerId);

            // Reload names for the response.
            var created = await _db.Orders
                .Include(o => o.Customer).Include(o => o.Merchant).Include(o => o.ParcelCategory)
                .AsNoTracking().FirstAsync(o => o.OrderId == order.OrderId);
            return ServiceResult<OrderDto>.Ok(created.ToDto());
        }

        public async Task<IReadOnlyList<OrderDto>> GetForCustomerAsync(Guid customerId, int page = 1, int pageSize = 20)
            => await QueryPagedAsync(o => o.CustomerId == customerId, page, pageSize);

        public async Task<IReadOnlyList<OrderDto>> GetForMerchantAsync(Guid merchantId, int page = 1, int pageSize = 20)
            => await QueryPagedAsync(o => o.MerchantId == merchantId, page, pageSize);

        public async Task<IReadOnlyList<OrderDto>> SearchForMerchantAsync(
            Guid merchantId, string? query, Guid? categoryId, string? status, int page = 1, int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var q = _db.Orders
                .Include(o => o.Customer).Include(o => o.Merchant)
                .Include(o => o.ParcelCategory).Include(o => o.Documents)
                .AsNoTracking()
                .Where(o => o.MerchantId == merchantId);

            if (!string.IsNullOrWhiteSpace(query))
            {
                var term = query.Trim();
                q = q.Where(o => o.TrackingNumber.Contains(term)
                              || o.OrderNumber.Contains(term)
                              || o.RecipientName.Contains(term));
            }

            if (categoryId.HasValue)
                q = q.Where(o => o.ParcelCategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var st))
                q = q.Where(o => o.Status == st);

            var orders = await q
                .OrderByDescending(o => o.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return orders.Select(o => o.ToDto()).ToList();
        }

        public async Task<ServiceResult<OrderDto>> GetByIdAsync(Guid orderId)
        {
            var order = await _db.Orders
                .Include(o => o.Customer).Include(o => o.Merchant).Include(o => o.ParcelCategory).Include(o => o.Documents)
                .AsNoTracking().FirstOrDefaultAsync(o => o.OrderId == orderId);
            return order is null
                ? ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound)
                : ServiceResult<OrderDto>.Ok(order.ToDto());
        }

        public async Task<ServiceResult<OrderDto>> GetByTrackingNumberAsync(string trackingNumber)
        {
            var tn = (trackingNumber ?? string.Empty).Trim();
            var order = await _db.Orders
                .Include(o => o.Customer).Include(o => o.Merchant).Include(o => o.ParcelCategory).Include(o => o.Documents)
                .AsNoTracking().FirstOrDefaultAsync(o => o.TrackingNumber == tn);
            return order is null
                ? ServiceResult<OrderDto>.Fail("Parcel not found.", ErrorType.NotFound)
                : ServiceResult<OrderDto>.Ok(order.ToDto());
        }

        public async Task<ServiceResult<OrderDto>> UpdateStatusAsync(Guid orderId, string status, string? ip = null,
                                                                     Guid? actorId = null, string? location = null)
        {
            if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var parsed))
                return ServiceResult<OrderDto>.Fail("Invalid order status.", ErrorType.Validation);

            var order = await _db.Orders.Include(o => o.Customer).Include(o => o.Merchant)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound);

            var now = DateTime.UtcNow;
            order.Status = parsed;
            order.UpdatedAtUtc = now;
            if (parsed == OrderStatus.Delivered)
                order.DeliveredAtUtc = now;

            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("OrderStatusChanged", actorId, $"Order {order.OrderNumber} -> {parsed}.", ip);

            // Every status change is a checkpoint on the customer's tracking timeline.
            await _tracking.AddEventAsync(order.OrderId, parsed, location, actorId: actorId, occurredAtUtc: now);

            return ServiceResult<OrderDto>.Ok(order.ToDto());
        }

        private async Task<IReadOnlyList<OrderDto>> QueryPagedAsync(
            System.Linq.Expressions.Expression<Func<Order, bool>> predicate, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 200) pageSize = 20;

            var orders = await _db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Merchant)
                .Include(o => o.ParcelCategory)
                .Include(o => o.Documents)
                .AsNoTracking()
                .Where(predicate)
                .OrderByDescending(o => o.CreatedAtUtc)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return orders.Select(o => o.ToDto()).ToList();
        }

        private async Task<string> GenerateOrderNumberAsync()
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var candidate = $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
                if (!await _db.Orders.AnyAsync(o => o.OrderNumber == candidate))
                    return candidate;
            }
            // Extremely unlikely fallback.
            return $"ORD-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        }

        /// <summary>
        /// Generates a unique, scannable tracking number: "CMS" + 10 digits.
        /// Digits-only keeps it friendly for Code128 barcodes and manual entry.
        /// </summary>
        private async Task<string> GenerateTrackingNumberAsync()
        {
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var digits = Random.Shared.NextInt64(0, 10_000_000_000L).ToString("D10");
                var candidate = $"CMS{digits}";
                if (!await _db.Orders.AnyAsync(o => o.TrackingNumber == candidate))
                    return candidate;
            }
            return $"CMS{DateTime.UtcNow:yyMMddHHmmssfff}";
        }
    }
}
