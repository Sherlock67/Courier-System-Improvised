using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record AddressDto
    {
        public Guid CustomerAddressId { get; init; }
        public string Label { get; init; } = string.Empty;
        public string? ContactName { get; init; }
        public string? ContactPhone { get; init; }
        public string AddressLine1 { get; init; } = string.Empty;
        public string? AddressLine2 { get; init; }
        public string City { get; init; } = string.Empty;
        public string? State { get; init; }
        public string? PostalCode { get; init; }
        public string Country { get; init; } = string.Empty;
        public bool IsDefault { get; init; }
    }

    public record SaveAddressRequest
    {
        [Required, MaxLength(50)] public string Label { get; init; } = string.Empty;
        [MaxLength(150)] public string? ContactName { get; init; }
        [Phone, MaxLength(30)] public string? ContactPhone { get; init; }
        [Required, MaxLength(200)] public string AddressLine1 { get; init; } = string.Empty;
        [MaxLength(200)] public string? AddressLine2 { get; init; }
        [Required, MaxLength(100)] public string City { get; init; } = string.Empty;
        [MaxLength(100)] public string? State { get; init; }
        [MaxLength(20)] public string? PostalCode { get; init; }
        [Required, MaxLength(100)] public string Country { get; init; } = string.Empty;
        public bool IsDefault { get; init; }
    }
}
