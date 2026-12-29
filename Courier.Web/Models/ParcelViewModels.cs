using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Models
{
    // ---------- Merchant parcel management ----------

    public class ParcelListViewModel
    {
        public IReadOnlyList<OrderDto> Parcels { get; set; } = new List<OrderDto>();
        public int Page { get; set; } = 1;
        public bool HasNextPage { get; set; }

        // Filters
        public string? Query { get; set; }
        public Guid? CategoryId { get; set; }
        public string? Status { get; set; }

        public IEnumerable<SelectListItem> CategoryOptions { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> StatusOptions { get; set; } = new List<SelectListItem>();
    }

    public class ParcelCreateViewModel
    {
        [Required]
        [Display(Name = "Customer")]
        public Guid CustomerId { get; set; }

        [Required, MaxLength(150)]
        [Display(Name = "Recipient name")]
        public string RecipientName { get; set; } = string.Empty;

        [Phone, MaxLength(30)]
        [Display(Name = "Recipient phone")]
        public string? RecipientPhone { get; set; }

        [Required, MaxLength(400)]
        [Display(Name = "Delivery address")]
        public string DeliveryAddress { get; set; } = string.Empty;

        [MaxLength(200)]
        [Display(Name = "Item description")]
        public string? ItemDescription { get; set; }

        [Display(Name = "Category")]
        public Guid? ParcelCategoryId { get; set; }

        [Range(0, 100_000)]
        [Display(Name = "Weight (kg)")]
        public decimal? WeightKg { get; set; }

        [Range(0, 100_000)]
        [Display(Name = "Length (cm)")]
        public decimal? LengthCm { get; set; }

        [Range(0, 100_000)]
        [Display(Name = "Width (cm)")]
        public decimal? WidthCm { get; set; }

        [Range(0, 100_000)]
        [Display(Name = "Height (cm)")]
        public decimal? HeightCm { get; set; }

        [MaxLength(500)]
        [Display(Name = "Delivery instructions")]
        public string? DeliveryInstructions { get; set; }

        [Range(0, 1_000_000)]
        [Display(Name = "Parcel value")]
        public decimal Amount { get; set; }

        [Range(0, 1_000_000)]
        [Display(Name = "COD amount")]
        public decimal CodAmount { get; set; }

        [Display(Name = "Parcel images / documents")]
        public List<IFormFile>? Files { get; set; }

        public IEnumerable<SelectListItem> CustomerOptions { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> CategoryOptions { get; set; } = new List<SelectListItem>();
    }

    public class ParcelDetailsViewModel
    {
        public OrderDto Parcel { get; set; } = default!;
        public IReadOnlyList<ParcelDocumentDto> Documents { get; set; } = new List<ParcelDocumentDto>();
        public string BarcodeSvg { get; set; } = string.Empty;
        public string QrSvg { get; set; } = string.Empty;

        /// <summary>Statuses the merchant may move this parcel to right now (empty once it is out of their hands).</summary>
        public IReadOnlyList<string> AllowedStatuses { get; set; } = new List<string>();
    }

    public class ParcelBulkUploadViewModel
    {
        [Display(Name = "CSV or Excel file")]
        public IFormFile? File { get; set; }

        public BulkImportResult? Result { get; set; }
    }

    // ---------- Admin: parcel categories ----------

    public class ParcelCategoryListViewModel
    {
        public IReadOnlyList<ParcelCategoryDto> Categories { get; set; } = new List<ParcelCategoryDto>();
    }

    public class ParcelCategoryFormViewModel
    {
        public Guid? ParcelCategoryId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        [Range(1, 60)]
        [Display(Name = "Delivery SLA (days)")]
        public int SlaDays { get; set; } = 3;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
