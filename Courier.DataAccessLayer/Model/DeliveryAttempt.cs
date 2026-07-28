using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>The outcome recorded for a single delivery attempt on an order.</summary>
    public enum DeliveryOutcome
    {
        Delivered = 0,
        Partial = 1,
        Failed = 2
    }

    /// <summary>Standard reasons a delivery attempt can fail.</summary>
    public enum DeliveryFailureReason
    {
        None = 0,
        CustomerUnavailable = 1,
        WrongOrIncompleteAddress = 2,
        CustomerRefused = 3,
        PhoneUnreachable = 4,
        RescheduleRequested = 5,
        DamagedInTransit = 6,
        Other = 7
    }

    /// <summary>
    /// A single delivery attempt against an order — who tried, when, the outcome, and
    /// (for failures) the reason. Successive attempts build the delivery history and
    /// drive reattempt scheduling.
    /// </summary>
    public class DeliveryAttempt
    {
        [Key]
        public Guid DeliveryAttemptId { get; set; }

        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        /// <summary>1-based attempt counter for the order.</summary>
        public int AttemptNumber { get; set; }

        /// <summary>The delivery agent who made the attempt.</summary>
        public Guid? AgentId { get; set; }
        public User? Agent { get; set; }

        public DeliveryOutcome Outcome { get; set; }

        // ---- success / partial details ----
        /// <summary>Parcels handed over on this attempt (for partial deliveries).</summary>
        public int? DeliveredItemCount { get; set; }
        /// <summary>Total parcels expected (for partial deliveries).</summary>
        public int? TotalItemCount { get; set; }

        /// <summary>Whether the recipient's OTP was verified for this attempt.</summary>
        public bool OtpVerified { get; set; }

        // ---- failure details ----
        public DeliveryFailureReason FailureReason { get; set; } = DeliveryFailureReason.None;

        [MaxLength(500)]
        public string? Notes { get; set; }

        /// <summary>When set, the next attempt was scheduled for this date.</summary>
        public DateTime? ReattemptScheduledDate { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }
}
