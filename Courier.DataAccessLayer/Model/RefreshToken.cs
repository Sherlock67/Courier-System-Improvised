using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// A persisted refresh token that lets a client obtain a new access token and
    /// gives the server a way to revoke a session (logout).
    /// </summary>
    public class RefreshToken
    {
        [Key]
        public Guid RefreshTokenId { get; set; }

        public Guid UserId { get; set; }
        public User? User { get; set; }

        /// <summary>SHA-256 hash of the token value. The raw token is never stored.</summary>
        [Required]
        [MaxLength(200)]
        public string TokenHash { get; set; } = string.Empty;

        public DateTime ExpiresAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? RevokedAtUtc { get; set; }

        public bool IsActive => RevokedAtUtc == null && DateTime.UtcNow < ExpiresAtUtc;
    }
}
