using System;
using System.ComponentModel.DataAnnotations;

namespace Courier.DataAccessLayer.Model
{
    /// <summary>
    /// A file attached to a parcel/order — a parcel photo, an invoice, a signed
    /// proof-of-delivery, etc. The binary lives on disk under wwwroot/uploads;
    /// this row keeps the metadata and the relative path.
    /// </summary>
    public class ParcelDocument
    {
        [Key]
        public Guid ParcelDocumentId { get; set; }

        /// <summary>The parcel (order) this file belongs to.</summary>
        public Guid OrderId { get; set; }
        public Order? Order { get; set; }

        /// <summary>Original file name as uploaded.</summary>
        [Required]
        [MaxLength(260)]
        public string FileName { get; set; } = string.Empty;

        /// <summary>Path relative to wwwroot, e.g. "uploads/parcels/{id}/{file}".</summary>
        [Required]
        [MaxLength(400)]
        public string StoredPath { get; set; } = string.Empty;

        [MaxLength(150)]
        public string ContentType { get; set; } = string.Empty;

        public long SizeBytes { get; set; }

        /// <summary>True when the file is an image (so the UI can show a thumbnail).</summary>
        public bool IsImage { get; set; }

        public DateTime UploadedAtUtc { get; set; }
    }
}
