namespace Courier.BusinessLayer.Dtos
{
    public record ActivityLogDto
    {
        public Guid ActivityLogId { get; init; }
        public Guid? UserId { get; init; }
        public string? Username { get; init; }
        public string Action { get; init; } = string.Empty;
        public string? Details { get; init; }
        public string? IpAddress { get; init; }
        public DateTime CreatedAtUtc { get; init; }
    }
}
