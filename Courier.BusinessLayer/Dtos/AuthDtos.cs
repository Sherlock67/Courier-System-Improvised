using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record RegisterRequest
    {
        [Required, MaxLength(100)] public string FirstName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string Username { get; init; } = string.Empty;
        [Required, EmailAddress, MaxLength(256)] public string Email { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string PhoneNumber { get; init; } = string.Empty;
        [Required, MinLength(8), MaxLength(128)] public string Password { get; init; } = string.Empty;
    }

    public record LoginRequest
    {
        [Required] public string UsernameOrEmail { get; init; } = string.Empty;
        [Required] public string Password { get; init; } = string.Empty;
    }

    public record RefreshRequest
    {
        [Required] public string RefreshToken { get; init; } = string.Empty;
    }

    public record LogoutRequest
    {
        [Required] public string RefreshToken { get; init; } = string.Empty;
    }

    public record AuthResponse
    {
        public string AccessToken { get; init; } = string.Empty;
        public string RefreshToken { get; init; } = string.Empty;
        public DateTime ExpiresAtUtc { get; init; }
        public UserDto User { get; init; } = default!;
    }
}
