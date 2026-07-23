using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>An entry in a customer's address book (delivery/pickup locations).</summary>
    public class CustomerAddress
    {
        [Key]
        public Guid CustomerAddressId { get; set; }

        public Guid UserId { get; set; }
        public User? User { get; set; }

        /// <summary>Friendly label such as "Home" or "Office".</summary>
        [Required]
        [MaxLength(50)]
        public string Label { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? ContactName { get; set; }

        [MaxLength(30)]
        public string? ContactPhone { get; set; }

        [Required]
        [MaxLength(200)]
        public string AddressLine1 { get; set; } = string.Empty;

        [MaxLength(200)]
        public string? AddressLine2 { get; set; }

        [Required]
        [MaxLength(100)]
        public string City { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? State { get; set; }

        [MaxLength(20)]
        public string? PostalCode { get; set; }

        [Required]
        [MaxLength(100)]
        public string Country { get; set; } = string.Empty;

        /// <summary>Marks the customer's default address (only one per customer).</summary>
        public bool IsDefault { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }
}
