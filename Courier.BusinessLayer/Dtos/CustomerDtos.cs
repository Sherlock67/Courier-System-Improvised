using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record CustomerRegisterRequest
    {
        [Required, MaxLength(100)] public string FirstName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string Username { get; init; } = string.Empty;
        [Required, EmailAddress, MaxLength(256)] public string Email { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string PhoneNumber { get; init; } = string.Empty;
        [Required, MinLength(8), MaxLength(128)] public string Password { get; init; } = string.Empty;
    }

    /// <summary>A customer row for search/listing, including light aggregate counts.</summary>
    public record CustomerListItemDto
    {
        public Guid UserId { get; init; }
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string Username { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string PhoneNumber { get; init; } = string.Empty;
        public bool IsActive { get; init; }
        public int OrderCount { get; init; }
        public int AddressCount { get; init; }
        public DateTime CreatedAtUtc { get; init; }
    }
}
