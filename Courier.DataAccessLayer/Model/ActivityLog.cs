using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// An audit record of a noteworthy action taken in the system
    /// (login, logout, profile update, user management, etc.).
    /// </summary>
    public class ActivityLog
    {
        [Key]
        public Guid ActivityLogId { get; set; }

        /// <summary>The user who performed the action, when known.</summary>
        public Guid? UserId { get; set; }
        public User? User { get; set; }

        [Required]
        [MaxLength(100)]
        public string Action { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Details { get; set; }

        [MaxLength(64)]
        public string? IpAddress { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }
}
