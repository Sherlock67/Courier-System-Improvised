using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// A classification for parcels (e.g. Documents, Electronics, Fragile, Food).
    /// Lets the courier apply handling rules and lets merchants tag shipments.
    /// </summary>
    public class ParcelCategory
    {
        [Key]
        public Guid ParcelCategoryId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        /// <summary>Whether the category can be assigned to new parcels.</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Delivery service-level target in days for parcels in this category. Used to set
        /// each parcel's estimated delivery date and to flag SLA breaches.
        /// </summary>
        public int SlaDays { get; set; } = 3;

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
