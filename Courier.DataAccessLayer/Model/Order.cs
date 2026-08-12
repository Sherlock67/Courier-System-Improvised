using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// A courier order/parcel/shipment. Carries the recipient, delivery, package and
    /// payment details a parcel needs, plus a scannable tracking number, an optional
    /// category and any attached documents/images.
    /// </summary>
    public class Order
    {
        [Key]
        public Guid OrderId { get; set; }

        /// <summary>Human-friendly, unique order reference (e.g. ORD-20260723-ABCD12).</summary>
        [Required]
        [MaxLength(30)]
        public string OrderNumber { get; set; } = string.Empty;

        /// <summary>Scannable tracking number, auto-generated and unique (e.g. CMS0012345678).</summary>
        [Required]
        [MaxLength(30)]
        public string TrackingNumber { get; set; } = string.Empty;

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

        /// <summary>Optional parcel category (Documents, Electronics, Fragile, …).</summary>
        public Guid? ParcelCategoryId { get; set; }
        public ParcelCategory? ParcelCategory { get; set; }

        /// <summary>Parcel weight in kilograms.</summary>
        public decimal? WeightKg { get; set; }

        /// <summary>Parcel dimensions in centimetres.</summary>
        public decimal? LengthCm { get; set; }
        public decimal? WidthCm { get; set; }
        public decimal? HeightCm { get; set; }

        /// <summary>Free-text handling / delivery instructions for the courier.</summary>
        [MaxLength(500)]
        public string? DeliveryInstructions { get; set; }

        /// <summary>Declared parcel value / order amount.</summary>
        public decimal Amount { get; set; }

        /// <summary>Cash-on-delivery amount to collect, if any.</summary>
        public decimal CodAmount { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        /// <summary>The pickup this parcel was collected on, when linked to one.</summary>
        public Guid? PickupId { get; set; }
        public Pickup? Pickup { get; set; }

        // ---- Delivery management ----

        /// <summary>The delivery agent (rider) responsible for delivering this parcel.</summary>
        public Guid? AssignedAgentId { get; set; }
        public User? AssignedAgent { get; set; }

        /// <summary>The date the parcel is planned onto an agent's delivery route.</summary>
        public DateTime? RouteDate { get; set; }

        /// <summary>Stop order within the agent's route for <see cref="RouteDate"/>.</summary>
        public int? RouteSequence { get; set; }

        /// <summary>One-time code the recipient provides to confirm delivery.</summary>
        [MaxLength(10)]
        public string? DeliveryOtp { get; set; }

        /// <summary>Whether the recipient's OTP has been verified.</summary>
        public bool OtpVerified { get; set; }

        /// <summary>Path (relative to wwwroot) of the captured recipient signature image.</summary>
        [MaxLength(400)]
        public string? SignaturePath { get; set; }

        /// <summary>How many delivery attempts have been made.</summary>
        public int DeliveryAttemptCount { get; set; }

        /// <summary>When a failed delivery has been scheduled for another attempt.</summary>
        public DateTime? ReattemptScheduledDate { get; set; }

        /// <summary>When the parcel is expected to reach the recipient; set when the order is booked.</summary>
        public DateTime? EstimatedDeliveryUtc { get; set; }

        /// <summary>When the parcel was actually delivered — stamped once the status reaches Delivered.</summary>
        public DateTime? DeliveredAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }

        /// <summary>Attached files — parcel photos, invoices, proof of delivery.</summary>
        public ICollection<ParcelDocument> Documents { get; set; } = new List<ParcelDocument>();

        /// <summary>Append-only checkpoint history that drives the tracking timeline.</summary>
        public ICollection<TrackingEvent> TrackingEvents { get; set; } = new List<TrackingEvent>();

        /// <summary>The history of delivery attempts for this order.</summary>
        public ICollection<DeliveryAttempt> DeliveryAttempts { get; set; } = new List<DeliveryAttempt>();

        /// <summary>Return-to-origin requests raised against this order.</summary>
        public ICollection<ParcelReturn> Returns { get; set; } = new List<ParcelReturn>();
    }
}
