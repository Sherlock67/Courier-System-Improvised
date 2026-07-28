using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    /// <summary>A rider (delivery agent) option for the assign-pickup dropdown.</summary>
    public record RiderOption(Guid UserId, string Name, string Phone);

    public record CreatePickupRequest
    {
        [Required, MaxLength(150)] public string ContactName { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string ContactPhone { get; init; } = string.Empty;
        [Required, MaxLength(400)] public string PickupAddress { get; init; } = string.Empty;
        [Range(1, 1000)] public int ItemCount { get; init; } = 1;
        [MaxLength(500)] public string? Notes { get; init; }
    }

    public record SchedulePickupRequest
    {
        [Required] public DateTime ScheduledDate { get; init; }
        [Required, MaxLength(40)] public string TimeSlot { get; init; } = string.Empty;
    }

    public record PickupDto
    {
        public Guid PickupId { get; init; }
        public string PickupNumber { get; init; } = string.Empty;

        public Guid? MerchantId { get; init; }
        public string? MerchantName { get; init; }

        public Guid RequestedByUserId { get; init; }
        public string? RequestedByName { get; init; }

        public string ContactName { get; init; } = string.Empty;
        public string ContactPhone { get; init; } = string.Empty;
        public string PickupAddress { get; init; } = string.Empty;
        public int ItemCount { get; init; }
        public string? Notes { get; init; }

        public string Status { get; init; } = string.Empty;

        public DateTime? ScheduledDate { get; init; }
        public string? TimeSlot { get; init; }

        public Guid? AssignedRiderId { get; init; }
        public string? AssignedRiderName { get; init; }

        public DateTime? ConfirmedAtUtc { get; init; }
        public string? ConfirmationNotes { get; init; }

        public DateTime CreatedAtUtc { get; init; }
        public DateTime UpdatedAtUtc { get; init; }

        /// <summary>Convenience: "2026-07-27 · 09:00–12:00" or null when not scheduled.</summary>
        public string? ScheduleText =>
            ScheduledDate.HasValue
                ? $"{ScheduledDate.Value:yyyy-MM-dd}{(string.IsNullOrWhiteSpace(TimeSlot) ? "" : " · " + TimeSlot)}"
                : null;
    }
}
