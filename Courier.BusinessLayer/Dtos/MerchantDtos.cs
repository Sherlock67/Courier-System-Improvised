using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record MerchantRegisterRequest
    {
        // Account
        [Required, MaxLength(100)] public string FirstName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string Username { get; init; } = string.Empty;
        [Required, EmailAddress, MaxLength(256)] public string Email { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string PhoneNumber { get; init; } = string.Empty;
        [Required, MinLength(8), MaxLength(128)] public string Password { get; init; } = string.Empty;

        // Business
        [Required, MaxLength(200)] public string BusinessName { get; init; } = string.Empty;
        [MaxLength(150)] public string? ContactPerson { get; init; }
        [EmailAddress, MaxLength(256)] public string? BusinessEmail { get; init; }
        [Phone, MaxLength(30)] public string? BusinessPhone { get; init; }
        [MaxLength(300)] public string? BusinessAddress { get; init; }
    }

    public record UpdateMerchantRequest
    {
        [Required, MaxLength(200)] public string BusinessName { get; init; } = string.Empty;
        [MaxLength(150)] public string? ContactPerson { get; init; }
        [EmailAddress, MaxLength(256)] public string? BusinessEmail { get; init; }
        [Phone, MaxLength(30)] public string? BusinessPhone { get; init; }
        [MaxLength(300)] public string? BusinessAddress { get; init; }
    }

    public record MerchantDto
    {
        public Guid MerchantId { get; init; }
        public Guid UserId { get; init; }
        public string BusinessName { get; init; } = string.Empty;
        public string? ContactPerson { get; init; }
        public string? BusinessEmail { get; init; }
        public string? BusinessPhone { get; init; }
        public string? BusinessAddress { get; init; }
        public bool IsApproved { get; init; }

        // From the linked account
        public string Username { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public bool IsActive { get; init; }
        public DateTime CreatedAtUtc { get; init; }
    }
}
