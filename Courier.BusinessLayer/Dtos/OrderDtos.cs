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

        /// <summary>Optional parcel category.</summary>
        public Guid? ParcelCategoryId { get; init; }
        [Range(0, 100_000)] public decimal? WeightKg { get; init; }
        [Range(0, 100_000)] public decimal? LengthCm { get; init; }
        [Range(0, 100_000)] public decimal? WidthCm { get; init; }
        [Range(0, 100_000)] public decimal? HeightCm { get; init; }
        [MaxLength(500)] public string? DeliveryInstructions { get; init; }

        [Range(0, 1_000_000)] public decimal Amount { get; init; }
        [Range(0, 1_000_000)] public decimal CodAmount { get; init; }
    }

    public record UpdateOrderStatusRequest
    {
        [Required] public string Status { get; init; } = string.Empty;

        /// <summary>Optional hub/city the scan happened at; shown on the customer's tracking timeline.</summary>
        [MaxLength(200)] public string? Location { get; init; }
    }

    public record OrderDto
    {
        public Guid OrderId { get; init; }
        public string OrderNumber { get; init; } = string.Empty;
        public string TrackingNumber { get; init; } = string.Empty;
        public Guid CustomerId { get; init; }
        public string? CustomerName { get; init; }
        public Guid? MerchantId { get; init; }
        public string? MerchantName { get; init; }
        public string RecipientName { get; init; } = string.Empty;
        public string RecipientPhone { get; init; } = string.Empty;
        public string DeliveryAddress { get; init; } = string.Empty;
        public string? ItemDescription { get; init; }
        public Guid? ParcelCategoryId { get; init; }
        public string? ParcelCategoryName { get; init; }
        public decimal? WeightKg { get; init; }
        public decimal? LengthCm { get; init; }
        public decimal? WidthCm { get; init; }
        public decimal? HeightCm { get; init; }
        public string? DeliveryInstructions { get; init; }
        public decimal Amount { get; init; }
        public decimal CodAmount { get; init; }
        public string Status { get; init; } = string.Empty;

        /// <summary>Expected delivery date, set when the parcel is booked.</summary>
        public DateTime? EstimatedDeliveryUtc { get; init; }

        /// <summary>When the parcel actually reached the recipient.</summary>
        public DateTime? DeliveredAtUtc { get; init; }

        public DateTime CreatedAtUtc { get; init; }
        public int DocumentCount { get; init; }

        // ---- Delivery management ----
        public Guid? AssignedAgentId { get; init; }
        public string? AssignedAgentName { get; init; }
        public DateTime? RouteDate { get; init; }
        public int? RouteSequence { get; init; }
        public bool OtpVerified { get; init; }
        public bool HasOtp { get; init; }
        public bool HasSignature { get; init; }
        public string? SignaturePath { get; init; }
        public int DeliveryAttemptCount { get; init; }
        public DateTime? ReattemptScheduledDate { get; init; }

        /// <summary>The pickup this parcel was collected on, when linked.</summary>
        public Guid? PickupId { get; init; }
        public string? PickupNumber { get; init; }

        // ---- SLA (derived from the estimate + actual delivery) ----
        private static readonly string[] ClosedStatuses = { "Delivered", "Cancelled", "Returned" };

        /// <summary>True when an undelivered parcel has passed its estimated delivery date.</summary>
        public bool IsLate =>
            DeliveredAtUtc is null
            && EstimatedDeliveryUtc.HasValue
            && EstimatedDeliveryUtc.Value < DateTime.UtcNow
            && !ClosedStatuses.Contains(Status);

        /// <summary>Whether a delivered parcel met its estimated delivery date (null if not delivered).</summary>
        public bool? DeliveredOnTime =>
            DeliveredAtUtc.HasValue && EstimatedDeliveryUtc.HasValue
                ? DeliveredAtUtc.Value <= EstimatedDeliveryUtc.Value
                : null;

        /// <summary>Convenience: "30 × 20 × 10 cm" or null when no dimensions set.</summary>
        public string? DimensionsText =>
            LengthCm.HasValue || WidthCm.HasValue || HeightCm.HasValue
                ? $"{Fmt(LengthCm)} × {Fmt(WidthCm)} × {Fmt(HeightCm)} cm"
                : null;

        private static string Fmt(decimal? v) => v.HasValue ? v.Value.ToString("0.##") : "—";
    }
}
