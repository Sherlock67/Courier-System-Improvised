using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record UpdateProfileRequest
    {
        [Required, MaxLength(100)] public string FirstName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string PhoneNumber { get; init; } = string.Empty;
    }

    public record ChangePasswordRequest
    {
        [Required] public string CurrentPassword { get; init; } = string.Empty;
        [Required, MinLength(8), MaxLength(128)] public string NewPassword { get; init; } = string.Empty;
    }

    public record ForgotPasswordRequest
    {
        [Required, EmailAddress] public string Email { get; init; } = string.Empty;
    }

    public record ResetPasswordRequest
    {
        [Required, EmailAddress] public string Email { get; init; } = string.Empty;
        [Required] public string Token { get; init; } = string.Empty;
        [Required, MinLength(8), MaxLength(128)] public string NewPassword { get; init; } = string.Empty;
    }

    /// <summary>
    /// Response for a password-reset request. In a production system the token would be
    /// emailed to the user; it is surfaced here to keep the flow testable without SMTP.
    /// </summary>
    public record ForgotPasswordResponse
    {
        public string Message { get; init; } = string.Empty;
        public string? ResetToken { get; init; }
        public DateTime? ExpiresAtUtc { get; init; }
    }
}
