using Courier.BusinessLayer.Common;
using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Data;
using Courier.DataAccessLayer.Model;
using Microsoft.EntityFrameworkCore;

namespace Courier.BusinessLayer.Services
{
    public interface IAnalyticsService
    {
        Task<AdminDashboardDto> GetAdminDashboardAsync();
        Task<CustomerDashboardDto> GetCustomerDashboardAsync(Guid customerId);
        Task<MerchantDashboardDto> GetMerchantDashboardAsync(Guid merchantId);
    }

    public class AnalyticsService : IAnalyticsService
    {
        private readonly ApplicationDbContext _db;

        public AnalyticsService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            var today = DateTime.UtcNow.Date;
            var weekStart = today.AddDays(-6); // 7-day window inclusive of today

            // Customer stats
            var totalCustomers = await _db.Users.CountAsync(u => u.RoleId == (int)RoleType.Customer);
            var activeCustomers = await _db.Users.CountAsync(u => u.RoleId == (int)RoleType.Customer && u.IsActive);
            var newCustomers = await _db.Users.CountAsync(u => u.RoleId == (int)RoleType.Customer && u.CreatedAtUtc >= weekStart);

            var totalMerchants = await _db.Merchants.CountAsync();

            // Order stats
            var totalOrders = await _db.Orders.CountAsync();
            var totalOrderValue = totalOrders == 0 ? 0m : await _db.Orders.SumAsync(o => o.Amount);
            var totalCod = totalOrders == 0 ? 0m : await _db.Orders.SumAsync(o => o.CodAmount);

            // Status breakdown (all statuses, in lifecycle order)
            var statusCounts = await _db.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();
            var statusMap = statusCounts.ToDictionary(x => x.Status, x => x.Count);

            var ordersByStatus = Enum.GetValues<OrderStatus>()
                .Select(s => new StatusCountDto(s.ToString(), statusMap.TryGetValue(s, out var c) ? c : 0))
                .ToList();

            int StatusOf(OrderStatus s) => statusMap.TryGetValue(s, out var c) ? c : 0;

            // 7-day trend (client-side grouping keeps it provider-agnostic)
            var recentDates = await _db.Orders
                .Where(o => o.CreatedAtUtc >= weekStart)
                .Select(o => o.CreatedAtUtc)
                .ToListAsync();

            var ordersLast7Days = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var day = weekStart.AddDays(offset);
                    var count = recentDates.Count(d => d.Date == day);
                    return new DailyCountDto(day.ToString("ddd"), count);
                })
                .ToList();

            // Top merchants by order count
            var merchantOrders = await _db.Orders
                .Where(o => o.MerchantId != null)
                .Select(o => new { o.MerchantId, o.Amount })
                .ToListAsync();

            var merchantNames = await _db.Merchants
                .ToDictionaryAsync(m => m.MerchantId, m => m.BusinessName);

            var topMerchants = merchantOrders
                .GroupBy(o => o.MerchantId!.Value)
                .Select(g => new TopMerchantDto(
                    g.Key,
                    merchantNames.TryGetValue(g.Key, out var name) ? name : "Unknown",
                    g.Count(),
                    g.Sum(x => x.Amount)))
                .OrderByDescending(m => m.OrderCount)
                .Take(5)
                .ToList();

            // Recent orders
            var recent = await _db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Merchant)
                .AsNoTracking()
                .OrderByDescending(o => o.CreatedAtUtc)
                .Take(8)
                .ToListAsync();

            return new AdminDashboardDto
            {
                TotalCustomers = totalCustomers,
                ActiveCustomers = activeCustomers,
                NewCustomersLast7Days = newCustomers,
                TotalMerchants = totalMerchants,
                TotalOrders = totalOrders,
                TotalOrderValue = totalOrderValue,
                TotalCod = totalCod,
                DeliveredOrders = StatusOf(OrderStatus.Delivered),
                PendingOrders = StatusOf(OrderStatus.Pending),
                InTransitOrders = StatusOf(OrderStatus.InTransit),
                OrdersLast7DaysTotal = recentDates.Count,
                OrdersByStatus = ordersByStatus,
                OrdersLast7Days = ordersLast7Days,
                TopMerchants = topMerchants,
                RecentOrders = recent.Select(o => o.ToDto()).ToList()
            };
        }

        public async Task<CustomerDashboardDto> GetCustomerDashboardAsync(Guid customerId)
        {
            var today = DateTime.UtcNow.Date;
            var weekStart = today.AddDays(-6);

            var orders = _db.Orders.Where(o => o.CustomerId == customerId);

            var totalOrders = await orders.CountAsync();
            var totalSpent = totalOrders == 0 ? 0m : await orders.SumAsync(o => o.Amount);
            var totalCod = totalOrders == 0 ? 0m : await orders.SumAsync(o => o.CodAmount);

            var statusCounts = await orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();
            var statusMap = statusCounts.ToDictionary(x => x.Status, x => x.Count);
            int StatusOf(OrderStatus s) => statusMap.TryGetValue(s, out var c) ? c : 0;

            var ordersByStatus = Enum.GetValues<OrderStatus>()
                .Select(s => new StatusCountDto(s.ToString(), StatusOf(s)))
                .ToList();

            var activeOrders = StatusOf(OrderStatus.Pending) + StatusOf(OrderStatus.Confirmed)
                + StatusOf(OrderStatus.PickedUp) + StatusOf(OrderStatus.InTransit);

            var recentDates = await orders
                .Where(o => o.CreatedAtUtc >= weekStart)
                .Select(o => o.CreatedAtUtc)
                .ToListAsync();

            var ordersLast7Days = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var day = weekStart.AddDays(offset);
                    return new DailyCountDto(day.ToString("ddd"), recentDates.Count(d => d.Date == day));
                })
                .ToList();

            var recent = await orders
                .Include(o => o.Merchant)
                .Include(o => o.Customer)
                .AsNoTracking()
                .OrderByDescending(o => o.CreatedAtUtc)
                .Take(6)
                .ToListAsync();

            var addressCount = await _db.CustomerAddresses.CountAsync(a => a.UserId == customerId);
            var defaultAddress = await _db.CustomerAddresses
                .Where(a => a.UserId == customerId && a.IsDefault)
                .Select(a => a.AddressLine1 + ", " + a.City + ", " + a.Country)
                .FirstOrDefaultAsync();

            return new CustomerDashboardDto
            {
                TotalOrders = totalOrders,
                DeliveredOrders = StatusOf(OrderStatus.Delivered),
                InTransitOrders = StatusOf(OrderStatus.InTransit),
                PendingOrders = StatusOf(OrderStatus.Pending),
                ActiveOrders = activeOrders,
                TotalSpent = totalSpent,
                TotalCod = totalCod,
                AddressCount = addressCount,
                DefaultAddress = defaultAddress,
                OrdersLast7DaysTotal = recentDates.Count,
                OrdersByStatus = ordersByStatus,
                OrdersLast7Days = ordersLast7Days,
                RecentOrders = recent.Select(o => o.ToDto()).ToList()
            };
        }

        public async Task<MerchantDashboardDto> GetMerchantDashboardAsync(Guid merchantId)
        {
            var today = DateTime.UtcNow.Date;
            var weekStart = today.AddDays(-6);

            var orders = _db.Orders.Where(o => o.MerchantId == merchantId);

            var totalOrders = await orders.CountAsync();
            var totalRevenue = totalOrders == 0 ? 0m : await orders.SumAsync(o => o.Amount);
            var totalCod = totalOrders == 0 ? 0m : await orders.SumAsync(o => o.CodAmount);
            var uniqueCustomers = await orders.Select(o => o.CustomerId).Distinct().CountAsync();

            var statusCounts = await orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();
            var statusMap = statusCounts.ToDictionary(x => x.Status, x => x.Count);
            int StatusOf(OrderStatus s) => statusMap.TryGetValue(s, out var c) ? c : 0;

            var ordersByStatus = Enum.GetValues<OrderStatus>()
                .Select(s => new StatusCountDto(s.ToString(), StatusOf(s)))
                .ToList();

            var activeOrders = StatusOf(OrderStatus.Pending) + StatusOf(OrderStatus.Confirmed)
                + StatusOf(OrderStatus.PickedUp) + StatusOf(OrderStatus.InTransit);

            var recentDates = await orders
                .Where(o => o.CreatedAtUtc >= weekStart)
                .Select(o => o.CreatedAtUtc)
                .ToListAsync();

            var ordersLast7Days = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var day = weekStart.AddDays(offset);
                    return new DailyCountDto(day.ToString("ddd"), recentDates.Count(d => d.Date == day));
                })
                .ToList();

            var recent = await orders
                .Include(o => o.Customer)
                .Include(o => o.Merchant)
                .AsNoTracking()
                .OrderByDescending(o => o.CreatedAtUtc)
                .Take(8)
                .ToListAsync();

            return new MerchantDashboardDto
            {
                TotalOrders = totalOrders,
                DeliveredOrders = StatusOf(OrderStatus.Delivered),
                InTransitOrders = StatusOf(OrderStatus.InTransit),
                PendingOrders = StatusOf(OrderStatus.Pending),
                ActiveOrders = activeOrders,
                TotalRevenue = totalRevenue,
                TotalCod = totalCod,
                UniqueCustomers = uniqueCustomers,
                OrdersLast7DaysTotal = recentDates.Count,
                OrdersByStatus = ordersByStatus,
                OrdersLast7Days = ordersLast7Days,
                RecentOrders = recent.Select(o => o.ToDto()).ToList()
            };
        }
    }
}
