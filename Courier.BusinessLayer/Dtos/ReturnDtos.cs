using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record ParcelReturnDto
    {
        public Guid ParcelReturnId { get; init; }
        public string ReturnNumber { get; init; } = string.Empty;
        public Guid OrderId { get; init; }
        public string? OrderNumber { get; init; }
        public string? TrackingNumber { get; init; }
        public string? RecipientName { get; init; }
        public string? MerchantName { get; init; }
        public string Reason { get; init; } = string.Empty;
        public string? Notes { get; init; }
        public string Status { get; init; } = string.Empty;
        public Guid RequestedByUserId { get; init; }
        public string? RequestedByName { get; init; }
        public Guid? AssignedAgentId { get; init; }
        public string? AssignedAgentName { get; init; }
        public string? ResolutionNotes { get; init; }
        public DateTime CreatedAtUtc { get; init; }
        public DateTime? CompletedAtUtc { get; init; }
    }

    public record CreateReturnRequest
    {
        [Required] public string Reason { get; init; } = string.Empty;
        [MaxLength(500)] public string? Notes { get; init; }
    }

    /// <summary>A selectable return reason for the request form (value + label).</summary>
    public record ReturnReasonOption(string Value, string Label);
}
