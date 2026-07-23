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
        Task<ServiceResult<OrderDto>> GetByIdAsync(Guid orderId);
        Task<ServiceResult<OrderDto>> UpdateStatusAsync(Guid orderId, string status, string? ip = null, Guid? actorId = null);
    }

    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _db;
        private readonly IActivityLogService _activityLog;

        public OrderService(ApplicationDbContext db, IActivityLogService activityLog)
        {
            _db = db;
            _activityLog = activityLog;
        }

        public async Task<ServiceResult<OrderDto>> CreateAsync(CreateOrderRequest request, Guid customerId, Guid? merchantId, string? ip = null)
        {
            if (!await _db.Users.AnyAsync(u => u.UserId == customerId))
                return ServiceResult<OrderDto>.Fail("Customer not found.", ErrorType.Validation);

            if (merchantId.HasValue && !await _db.Merchants.AnyAsync(m => m.MerchantId == merchantId.Value))
                return ServiceResult<OrderDto>.Fail("Merchant not found.", ErrorType.Validation);

            var now = DateTime.UtcNow;
            var order = new Order
            {
                OrderId = Guid.NewGuid(),
                OrderNumber = await GenerateOrderNumberAsync(),
                CustomerId = customerId,
                MerchantId = merchantId,
                RecipientName = request.RecipientName.Trim(),
                RecipientPhone = request.RecipientPhone?.Trim() ?? string.Empty,
                DeliveryAddress = request.DeliveryAddress.Trim(),
                ItemDescription = request.ItemDescription?.Trim(),
                Amount = request.Amount,
                CodAmount = request.CodAmount,
                Status = OrderStatus.Pending,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("OrderCreated", merchantId.HasValue ? null : customerId,
                $"Order {order.OrderNumber} created.", ip);

            // Reload names for the response.
            var created = await _db.Orders.Include(o => o.Customer).Include(o => o.Merchant)
                .AsNoTracking().FirstAsync(o => o.OrderId == order.OrderId);
            return ServiceResult<OrderDto>.Ok(created.ToDto());
        }

        public async Task<IReadOnlyList<OrderDto>> GetForCustomerAsync(Guid customerId, int page = 1, int pageSize = 20)
            => await QueryPagedAsync(o => o.CustomerId == customerId, page, pageSize);

        public async Task<IReadOnlyList<OrderDto>> GetForMerchantAsync(Guid merchantId, int page = 1, int pageSize = 20)
            => await QueryPagedAsync(o => o.MerchantId == merchantId, page, pageSize);

        public async Task<ServiceResult<OrderDto>> GetByIdAsync(Guid orderId)
        {
            var order = await _db.Orders.Include(o => o.Customer).Include(o => o.Merchant)
                .AsNoTracking().FirstOrDefaultAsync(o => o.OrderId == orderId);
            return order is null
                ? ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound)
                : ServiceResult<OrderDto>.Ok(order.ToDto());
        }

        public async Task<ServiceResult<OrderDto>> UpdateStatusAsync(Guid orderId, string status, string? ip = null, Guid? actorId = null)
        {
            if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var parsed))
                return ServiceResult<OrderDto>.Fail("Invalid order status.", ErrorType.Validation);

            var order = await _db.Orders.Include(o => o.Customer).Include(o => o.Merchant)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order is null)
                return ServiceResult<OrderDto>.Fail("Order not found.", ErrorType.NotFound);

            order.Status = parsed;
            order.UpdatedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await _activityLog.LogAsync("OrderStatusChanged", actorId, $"Order {order.OrderNumber} -> {parsed}.", ip);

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
    }
}
