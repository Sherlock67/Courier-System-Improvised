using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    /// <summary>A delivery agent option for assignment dropdowns.</summary>
    public record AgentOption(Guid UserId, string Name, string Phone, int ActiveDeliveries);

    /// <summary>One recorded delivery attempt for an order.</summary>
    public record DeliveryAttemptDto
    {
        public Guid DeliveryAttemptId { get; init; }
        public Guid OrderId { get; init; }
        public int AttemptNumber { get; init; }
        public Guid? AgentId { get; init; }
        public string? AgentName { get; init; }
        public string Outcome { get; init; } = string.Empty;
        public int? DeliveredItemCount { get; init; }
        public int? TotalItemCount { get; init; }
        public bool OtpVerified { get; init; }
        public string? FailureReason { get; init; }
        public string? Notes { get; init; }
        public DateTime? ReattemptScheduledDate { get; init; }
        public DateTime CreatedAtUtc { get; init; }
    }

    /// <summary>Confirm a (full or partial) delivery.</summary>
    public record ConfirmDeliveryRequest
    {
        /// <summary>True to record a partial delivery instead of a full one.</summary>
        public bool IsPartial { get; init; }

        [Range(0, 10000)] public int? DeliveredItemCount { get; init; }
        [Range(1, 10000)] public int? TotalItemCount { get; init; }

        /// <summary>Signature image as a data URL ("data:image/png;base64,...").</summary>
        public string? SignatureDataUrl { get; init; }

        [MaxLength(500)] public string? Notes { get; init; }
    }

    /// <summary>Record a failed delivery attempt and (optionally) schedule a reattempt.</summary>
    public record FailDeliveryRequest
    {
        [Required] public string Reason { get; init; } = string.Empty;
        [MaxLength(500)] public string? Notes { get; init; }
        public DateTime? ReattemptDate { get; init; }
    }

    /// <summary>Available failure reasons for the fail-delivery form (value + label).</summary>
    public record FailureReasonOption(string Value, string Label);
}
