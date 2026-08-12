using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Models
{
    /// <summary>Admin delivery board: filterable list of orders and their delivery state.</summary>
    public class DeliveryBoardViewModel
    {
        public IReadOnlyList<OrderDto> Orders { get; set; } = new List<OrderDto>();
        public int Page { get; set; } = 1;
        public bool HasNextPage { get; set; }

        public string? Status { get; set; }
        public Guid? AgentId { get; set; }
        public DateTime? RouteDate { get; set; }
        public string? Assigned { get; set; } // "yes" | "no" | null
        public bool LateOnly { get; set; }

        public IEnumerable<SelectListItem> AgentOptions { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> StatusOptions { get; set; } = new List<SelectListItem>();
    }

    /// <summary>An agent's own delivery route/queue.</summary>
    public class AgentRouteViewModel
    {
        public IReadOnlyList<OrderDto> Stops { get; set; } = new List<OrderDto>();
        public DateTime? RouteDate { get; set; }
        public bool ShowingToday { get; set; }
    }

    /// <summary>Printable run sheet / manifest for an agent's route.</summary>
    public class ManifestViewModel
    {
        public IReadOnlyList<OrderDto> Stops { get; set; } = new List<OrderDto>();
        public string AgentName { get; set; } = "";
        public DateTime? RouteDate { get; set; }
        public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;

        public decimal TotalCod => Stops.Sum(s => s.CodAmount);
        public int StopCount => Stops.Count;
    }

    /// <summary>Delivery detail + the actions available to the current role.</summary>
    public class DeliveryDetailsViewModel
    {
        public OrderDto Order { get; set; } = default!;
        public IReadOnlyList<DeliveryAttemptDto> Attempts { get; set; } = new List<DeliveryAttemptDto>();
        public IReadOnlyList<ParcelDocumentDto> Documents { get; set; } = new List<ParcelDocumentDto>();

        public IEnumerable<SelectListItem> AgentOptions { get; set; } = new List<SelectListItem>();

        public bool CanAssign { get; set; }   // admin, non-terminal
        public bool CanDeliver { get; set; }  // admin or assigned agent, active + out for delivery/assigned
        public bool CanReattempt { get; set; }// failed order

        /// <summary>Whether a return-to-origin can be raised for this parcel.</summary>
        public bool CanReturn { get; set; }

        /// <summary>An open return for this parcel, if any.</summary>
        public ParcelReturnDto? ActiveReturn { get; set; }

        /// <summary>OTP just generated (shown once in demo mode).</summary>
        public string? SentOtp { get; set; }
    }

    /// <summary>Confirm a full or partial delivery (OTP, signature, POD photo).</summary>
    public class ConfirmDeliveryViewModel
    {
        public Guid OrderId { get; set; }
        public OrderDto? Order { get; set; }

        public bool IsPartial { get; set; }

        [Range(1, 10000)]
        [Display(Name = "Parcels delivered")]
        public int? DeliveredItemCount { get; set; }

        [Range(1, 10000)]
        [Display(Name = "Total parcels")]
        public int? TotalItemCount { get; set; }

        /// <summary>Signature drawn on the canvas, as a PNG data URL.</summary>
        public string? SignatureDataUrl { get; set; }

        [MaxLength(500)]
        [Display(Name = "Delivery notes")]
        public string? Notes { get; set; }

        [Display(Name = "OTP code")]
        public string? OtpCode { get; set; }
    }

    /// <summary>Route planning: assign an ordered set of deliveries to an agent for a date.</summary>
    public class PlanRouteViewModel
    {
        [Required]
        [Display(Name = "Delivery agent")]
        public Guid? AgentId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Route date")]
        public DateTime RouteDate { get; set; } = DateTime.UtcNow.Date;

        /// <summary>Ids of the selected orders (posted from checkboxes).</summary>
        public List<Guid> SelectedOrderIds { get; set; } = new();

        /// <summary>Parallel sequence values for each candidate (posted alongside ids).</summary>
        public List<int> Sequences { get; set; } = new();

        public IReadOnlyList<OrderDto> Candidates { get; set; } = new List<OrderDto>();
        public IEnumerable<SelectListItem> AgentOptions { get; set; } = new List<SelectListItem>();
    }

    /// <summary>Record a failed delivery.</summary>
    public class FailDeliveryViewModel
    {
        public Guid OrderId { get; set; }
        public OrderDto? Order { get; set; }

        [Required]
        [Display(Name = "Failure reason")]
        public string Reason { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Schedule reattempt for")]
        public DateTime? ReattemptDate { get; set; }

        public IEnumerable<SelectListItem> ReasonOptions { get; set; } = new List<SelectListItem>();
    }
}
