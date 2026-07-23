using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// A single-use, time-limited token issued for the "forgot password" flow.
    /// Only a hash of the token is stored; the raw token is delivered to the user.
    /// </summary>
    public class PasswordResetToken
    {
        [Key]
        public Guid PasswordResetTokenId { get; set; }

        public Guid UserId { get; set; }
        public User? User { get; set; }

        [Required]
        [MaxLength(200)]
        public string TokenHash { get; set; } = string.Empty;

        public DateTime ExpiresAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UsedAtUtc { get; set; }

        public bool IsActive => UsedAtUtc == null && DateTime.UtcNow < ExpiresAtUtc;
    }
}
