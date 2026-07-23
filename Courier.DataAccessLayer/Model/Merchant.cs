using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// Business profile for a user with the Merchant role. Holds the company details a
    /// merchant needs to ship parcels and to integrate with the courier's API.
    /// </summary>
    public class Merchant
    {
        [Key]
        public Guid MerchantId { get; set; }

        /// <summary>The owning user account (one-to-one with a Merchant-role user).</summary>
        public Guid UserId { get; set; }
        public User? User { get; set; }

        [Required]
        [MaxLength(200)]
        public string BusinessName { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? ContactPerson { get; set; }

        [MaxLength(256)]
        public string? BusinessEmail { get; set; }

        [MaxLength(30)]
        public string? BusinessPhone { get; set; }

        [MaxLength(300)]
        public string? BusinessAddress { get; set; }

        /// <summary>Whether an admin has approved the merchant for shipping.</summary>
        public bool IsApproved { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
