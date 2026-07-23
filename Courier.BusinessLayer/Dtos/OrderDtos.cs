using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record CreateOrderRequest
    {
        /// <summary>
        /// The customer this order is for. Ignored when a customer books for themselves
        /// (the caller supplies their own id); required when a merchant/admin creates it.
        /// </summary>
        public Guid? CustomerId { get; init; }

        [Required, MaxLength(150)] public string RecipientName { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string RecipientPhone { get; init; } = string.Empty;
        [Required, MaxLength(400)] public string DeliveryAddress { get; init; } = string.Empty;
        [MaxLength(200)] public string? ItemDescription { get; init; }
        [Range(0, 1_000_000)] public decimal Amount { get; init; }
        [Range(0, 1_000_000)] public decimal CodAmount { get; init; }
    }

    public record UpdateOrderStatusRequest
    {
        [Required] public string Status { get; init; } = string.Empty;
    }

    public record OrderDto
    {
        public Guid OrderId { get; init; }
        public string OrderNumber { get; init; } = string.Empty;
        public Guid CustomerId { get; init; }
        public string? CustomerName { get; init; }
        public Guid? MerchantId { get; init; }
        public string? MerchantName { get; init; }
        public string RecipientName { get; init; } = string.Empty;
        public string RecipientPhone { get; init; } = string.Empty;
        public string DeliveryAddress { get; init; } = string.Empty;
        public string? ItemDescription { get; init; }
        public decimal Amount { get; init; }
        public decimal CodAmount { get; init; }
        public string Status { get; init; } = string.Empty;
        public DateTime CreatedAtUtc { get; init; }
    }
}
