using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// A request for a courier rider to collect one or more parcels from a merchant
    /// (or customer) location. Carries the pickup contact/address, an optional schedule
    /// (date + time slot), the assigned delivery agent (rider), and a confirmation once
    /// the parcels have been collected.
    /// </summary>
    public class Pickup
    {
        [Key]
        public Guid PickupId { get; set; }

        /// <summary>Human-friendly, unique pickup reference (e.g. PU-20260727-ABCD12).</summary>
        [Required]
        [MaxLength(30)]
        public string PickupNumber { get; set; } = string.Empty;

        /// <summary>The merchant the pickup is for, when raised by/for a merchant.</summary>
        public Guid? MerchantId { get; set; }
        public Merchant? Merchant { get; set; }

        /// <summary>The user who raised the request (merchant or admin acting on their behalf).</summary>
        public Guid RequestedByUserId { get; set; }
        public User? RequestedByUser { get; set; }

        [Required]
        [MaxLength(150)]
        public string ContactName { get; set; } = string.Empty;

        [MaxLength(30)]
        public string ContactPhone { get; set; } = string.Empty;

        /// <summary>The address the parcels should be collected from.</summary>
        [Required]
        [MaxLength(400)]
        public string PickupAddress { get; set; } = string.Empty;

        /// <summary>How many parcels are expected at this pickup.</summary>
        public int ItemCount { get; set; } = 1;

        [MaxLength(500)]
        public string? Notes { get; set; }

        public PickupStatus Status { get; set; } = PickupStatus.Requested;

        // ---- Scheduling ----
        /// <summary>The date the pickup is scheduled for (set when scheduled).</summary>
        public DateTime? ScheduledDate { get; set; }

        /// <summary>A human-friendly time window, e.g. "09:00–12:00".</summary>
        [MaxLength(40)]
        public string? TimeSlot { get; set; }

        // ---- Assignment ----
        /// <summary>The delivery agent (rider) assigned to collect the parcels.</summary>
        public Guid? AssignedRiderId { get; set; }
        public User? AssignedRider { get; set; }

        // ---- Confirmation ----
        /// <summary>When the pickup was confirmed as collected.</summary>
        public DateTime? ConfirmedAtUtc { get; set; }

        /// <summary>The user who confirmed the collection (rider or admin).</summary>
        public Guid? ConfirmedByUserId { get; set; }

        [MaxLength(300)]
        public string? ConfirmationNotes { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }
}
