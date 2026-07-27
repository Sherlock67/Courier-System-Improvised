using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    /// <summary>A single checkpoint in a parcel's journey, as shown on the timeline.</summary>
    public record TrackingEventDto
    {
        public Guid TrackingEventId { get; init; }
        public Guid OrderId { get; init; }

        /// <summary>Enum name (Pending, InTransit, …) — also used as the CSS status slug.</summary>
        public string Status { get; init; } = string.Empty;

        /// <summary>Friendly label for the status, e.g. "In transit".</summary>
        public string StatusLabel { get; init; } = string.Empty;

        public string? Location { get; init; }
        public string Description { get; init; } = string.Empty;
        public DateTime OccurredAtUtc { get; init; }
    }

    /// <summary>
    /// One milestone on the canonical delivery journey (placed → confirmed → picked up
    /// → in transit → delivered), flagged with whether the parcel has reached it yet.
    /// </summary>
    public record TrackingStepDto
    {
        public string Status { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string Caption { get; init; } = string.Empty;
        public bool IsReached { get; init; }
        public bool IsCurrent { get; init; }
        public DateTime? ReachedAtUtc { get; init; }
        public string? Location { get; init; }
    }

    /// <summary>Everything the customer-facing tracking page shows for one parcel.</summary>
    public record TrackingResultDto
    {
        public OrderDto Parcel { get; init; } = default!;

        /// <summary>Full checkpoint history, newest first.</summary>
        public IReadOnlyList<TrackingEventDto> Timeline { get; init; } = new List<TrackingEventDto>();

        /// <summary>The canonical journey milestones, in order.</summary>
        public IReadOnlyList<TrackingStepDto> Steps { get; init; } = new List<TrackingStepDto>();

        /// <summary>Where the parcel was last scanned, when a location is known.</summary>
        public string? CurrentLocation { get; init; }

        /// <summary>Timestamp of the most recent checkpoint.</summary>
        public DateTime? LastUpdatedUtc { get; init; }

        public DateTime? EstimatedDeliveryUtc { get; init; }
        public DateTime? DeliveredAtUtc { get; init; }

        /// <summary>0–100, how far along the canonical journey the parcel is.</summary>
        public int ProgressPercent { get; init; }

        /// <summary>One-line summary, e.g. "Arriving by 30 Jul 2026".</summary>
        public string Headline { get; init; } = string.Empty;

        public bool IsDelivered { get; init; }

        /// <summary>True once the parcel is delivered, cancelled or returned — nothing more will happen.</summary>
        public bool IsClosed { get; init; }

        /// <summary>True when the estimated delivery date has passed and the parcel is still on the road.</summary>
        public bool IsLate { get; init; }

        /// <summary>Days the parcel spent in the network, once delivered.</summary>
        public int? TransitDays { get; init; }
    }

    /// <summary>A closed (delivered/cancelled/returned) parcel row in the delivery history.</summary>
    public record DeliveryHistoryItemDto
    {
        public Guid OrderId { get; init; }
        public string OrderNumber { get; init; } = string.Empty;
        public string TrackingNumber { get; init; } = string.Empty;
        public string RecipientName { get; init; } = string.Empty;
        public string DeliveryAddress { get; init; } = string.Empty;
        public string? ItemDescription { get; init; }
        public string? MerchantName { get; init; }
        public string Status { get; init; } = string.Empty;
        public decimal Amount { get; init; }
        public decimal CodAmount { get; init; }
        public DateTime CreatedAtUtc { get; init; }
        public DateTime? DeliveredAtUtc { get; init; }
        public DateTime? EstimatedDeliveryUtc { get; init; }
        public string? LastLocation { get; init; }

        /// <summary>Days from booking to delivery, when delivered.</summary>
        public int? TransitDays { get; init; }

        /// <summary>True when the parcel was delivered on or before its estimated date.</summary>
        public bool? DeliveredOnTime { get; init; }
    }

    /// <summary>A page of the customer's delivery history, plus lifetime totals.</summary>
    public record DeliveryHistoryDto
    {
        public IReadOnlyList<DeliveryHistoryItemDto> Items { get; init; } = new List<DeliveryHistoryItemDto>();
        public int Page { get; init; } = 1;
        public bool HasNextPage { get; init; }

        public int DeliveredCount { get; init; }
        public int ReturnedCount { get; init; }
        public int CancelledCount { get; init; }
        public int InProgressCount { get; init; }

        /// <summary>Average booking-to-delivery time across delivered parcels, in days.</summary>
        public double? AverageTransitDays { get; init; }

        /// <summary>Share of delivered parcels that arrived on or before the estimate (0–100).</summary>
        public int? OnTimePercent { get; init; }
    }

    /// <summary>Lookup request from the "track your parcel" form.</summary>
    public record TrackParcelRequest
    {
        [Required(ErrorMessage = "Enter a tracking number.")]
        [MaxLength(30)]
        public string TrackingNumber { get; init; } = string.Empty;
    }
}
