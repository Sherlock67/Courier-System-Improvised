using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// A lean courier order/shipment. Enough to support customer order history and merchant
    /// shipments; a fuller order/shipment module can extend this later.
    /// </summary>
    public class Order
    {
        [Key]
        public Guid OrderId { get; set; }

        /// <summary>Human-friendly, unique order reference (e.g. ORD-20260723-ABCD12).</summary>
        [Required]
        [MaxLength(30)]
        public string OrderNumber { get; set; } = string.Empty;

        /// <summary>The customer (recipient / account owner) this order belongs to.</summary>
        public Guid CustomerId { get; set; }
        public User? Customer { get; set; }

        /// <summary>The merchant who shipped the parcel, when applicable.</summary>
        public Guid? MerchantId { get; set; }
        public Merchant? Merchant { get; set; }

        [Required]
        [MaxLength(150)]
        public string RecipientName { get; set; } = string.Empty;

        [MaxLength(30)]
        public string RecipientPhone { get; set; } = string.Empty;

        [Required]
        [MaxLength(400)]
        public string DeliveryAddress { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? ItemDescription { get; set; }

        /// <summary>Declared parcel value / order amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Cash-on-delivery amount to collect, if any.</summary>
        public decimal CodAmount { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }
}
