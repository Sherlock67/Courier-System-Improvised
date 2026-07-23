namespace Courier.BusinessLayer.Dtos
{
    public record StatusCountDto(string Status, int Count);

    public record DailyCountDto(string Label, int Count);

    public record TopMerchantDto(Guid MerchantId, string BusinessName, int OrderCount, decimal Revenue);

    /// <summary>Aggregated analytics for the admin dashboard.</summary>
    public record AdminDashboardDto
    {
        // Customers
        public int TotalCustomers { get; init; }
        public int ActiveCustomers { get; init; }
        public int NewCustomersLast7Days { get; init; }

        // Merchants
        public int TotalMerchants { get; init; }

        // Orders
        public int TotalOrders { get; init; }
        public decimal TotalOrderValue { get; init; }
        public decimal TotalCod { get; init; }
        public int DeliveredOrders { get; init; }
        public int PendingOrders { get; init; }
        public int InTransitOrders { get; init; }
        public int OrdersLast7DaysTotal { get; init; }

        public IReadOnlyList<StatusCountDto> OrdersByStatus { get; init; } = new List<StatusCountDto>();
        public IReadOnlyList<DailyCountDto> OrdersLast7Days { get; init; } = new List<DailyCountDto>();
        public IReadOnlyList<TopMerchantDto> TopMerchants { get; init; } = new List<TopMerchantDto>();
        public IReadOnlyList<OrderDto> RecentOrders { get; init; } = new List<OrderDto>();
    }

    /// <summary>Aggregated analytics for a single merchant's own dashboard.</summary>
    public record MerchantDashboardDto
    {
        public int TotalOrders { get; init; }
        public int DeliveredOrders { get; init; }
        public int InTransitOrders { get; init; }
        public int PendingOrders { get; init; }
        public int ActiveOrders { get; init; }
        public decimal TotalRevenue { get; init; }
        public decimal TotalCod { get; init; }
        public int UniqueCustomers { get; init; }
        public int OrdersLast7DaysTotal { get; init; }

        public IReadOnlyList<StatusCountDto> OrdersByStatus { get; init; } = new List<StatusCountDto>();
        public IReadOnlyList<DailyCountDto> OrdersLast7Days { get; init; } = new List<DailyCountDto>();
        public IReadOnlyList<OrderDto> RecentOrders { get; init; } = new List<OrderDto>();
    }

    /// <summary>Aggregated analytics for a single customer's own dashboard.</summary>
    public record CustomerDashboardDto
    {
        public int TotalOrders { get; init; }
        public int DeliveredOrders { get; init; }
        public int InTransitOrders { get; init; }
        public int PendingOrders { get; init; }
        public int ActiveOrders { get; init; }
        public decimal TotalSpent { get; init; }
        public decimal TotalCod { get; init; }
        public int AddressCount { get; init; }
        public string? DefaultAddress { get; init; }
        public int OrdersLast7DaysTotal { get; init; }

        public IReadOnlyList<StatusCountDto> OrdersByStatus { get; init; } = new List<StatusCountDto>();
        public IReadOnlyList<DailyCountDto> OrdersLast7Days { get; init; } = new List<DailyCountDto>();
        public IReadOnlyList<OrderDto> RecentOrders { get; init; } = new List<OrderDto>();
    }
}
