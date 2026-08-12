using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    // ---------- Categories ----------

    public record ParcelCategoryDto
    {
        public Guid ParcelCategoryId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public bool IsActive { get; init; }
        public int ParcelCount { get; init; }
        public int SlaDays { get; init; }
    }

    public record SaveParcelCategoryRequest
    {
        [Required, MaxLength(100)] public string Name { get; init; } = string.Empty;
        [MaxLength(300)] public string? Description { get; init; }
        public bool IsActive { get; init; } = true;
        [Range(1, 60)] public int SlaDays { get; init; } = 3;
    }

    // ---------- Documents ----------

    public record ParcelDocumentDto
    {
        public Guid ParcelDocumentId { get; init; }
        public Guid OrderId { get; init; }
        public string FileName { get; init; } = string.Empty;
        public string StoredPath { get; init; } = string.Empty;
        public string ContentType { get; init; } = string.Empty;
        public long SizeBytes { get; init; }
        public bool IsImage { get; init; }
        public DateTime UploadedAtUtc { get; init; }
    }

    // ---------- Bulk import ----------

    /// <summary>Outcome of a bulk parcel upload: how many rows succeeded and per-row errors.</summary>
    public record BulkImportResult
    {
        public int TotalRows { get; init; }
        public int Created { get; init; }
        public List<BulkImportError> Errors { get; init; } = new();
        public List<string> TrackingNumbers { get; init; } = new();
        public bool HasErrors => Errors.Count > 0;
    }

    public record BulkImportError
    {
        /// <summary>1-based row number in the uploaded file (excluding the header).</summary>
        public int Row { get; init; }
        public string Message { get; init; } = string.Empty;
    }
}
