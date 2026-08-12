using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>Why a parcel is being returned to its sender.</summary>
    public enum ReturnReason
    {
        Undeliverable = 0,
        CustomerRefused = 1,
        MaxAttemptsReached = 2,
        WrongOrIncompleteAddress = 3,
        CustomerRequested = 4,
        DamagedInTransit = 5,
        Other = 6
    }

    /// <summary>Lifecycle of a return-to-origin (RTO): Requested → Approved → Completed.</summary>
    public enum ReturnStatus
    {
        Requested = 0,
        Approved = 1,
        Completed = 2,
        Rejected = 3
    }

    /// <summary>
    /// A return-to-origin request for an order. Raised when a parcel cannot be delivered
    /// (or the recipient refuses it), reviewed by an admin, optionally carried back by an
    /// agent, and completed once the parcel is back with the sender.
    /// </summary>
    public class ParcelReturn
    {
        [Key]
        public Guid ParcelReturnId { get; set; }

        [Required]
        [MaxLength(30)]
        public string ReturnNumber { get; set; } = string.Empty;

        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        public ReturnReason Reason { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public ReturnStatus Status { get; set; } = ReturnStatus.Requested;

        /// <summary>Who raised the return (agent or admin).</summary>
        public Guid RequestedByUserId { get; set; }
        public User? RequestedByUser { get; set; }

        /// <summary>The admin who approved/rejected it.</summary>
        public Guid? ReviewedByUserId { get; set; }

        /// <summary>The agent tasked with carrying the parcel back, when assigned.</summary>
        public Guid? AssignedAgentId { get; set; }
        public User? AssignedAgent { get; set; }

        [MaxLength(500)]
        public string? ResolutionNotes { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
    }
}
