using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// One checkpoint ("scan") in a parcel's journey. The table is append-only: every
    /// status change writes a row, so the customer-facing delivery timeline, the
    /// current location and the delivery history are all read straight off this history
    /// instead of being derived from the order's single current status.
    /// </summary>
    public class TrackingEvent
    {
        [Key]
        public Guid TrackingEventId { get; set; }

        /// <summary>The parcel (order) this checkpoint belongs to.</summary>
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        /// <summary>Status the parcel reached at this checkpoint.</summary>
        public OrderStatus Status { get; set; }

        /// <summary>Hub / city the parcel was scanned at, when known.</summary>
        [MaxLength(200)]
        public string? Location { get; set; }

        /// <summary>Customer-facing description, e.g. "Arrived at Dhaka sorting hub".</summary>
        [Required]
        [MaxLength(300)]
        public string Description { get; set; } = string.Empty;

        /// <summary>When the checkpoint happened (not when the row was written).</summary>
        public DateTime OccurredAtUtc { get; set; }

        /// <summary>Staff member who recorded the scan, when it came from a person.</summary>
        public Guid? RecordedByUserId { get; set; }
    }
}
