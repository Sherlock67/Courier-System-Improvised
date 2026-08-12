using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;

namespace Courier.Web.Models
{
    /// <summary>Form for raising a new pickup request.</summary>
    public class PickupRequestViewModel
    {
        [Required, MaxLength(150)]
        [Display(Name = "Contact name")]
        public string ContactName { get; set; } = string.Empty;

        [Phone, MaxLength(30)]
        [Display(Name = "Contact phone")]
        public string ContactPhone { get; set; } = string.Empty;

        [Required, MaxLength(400)]
        [Display(Name = "Pickup address")]
        public string PickupAddress { get; set; } = string.Empty;

        [Range(1, 1000)]
        [Display(Name = "Number of parcels")]
        public int ItemCount { get; set; } = 1;

        [MaxLength(500)]
        [Display(Name = "Notes for the rider")]
        public string? Notes { get; set; }

        /// <summary>Ids of the merchant's parcels attached to this pickup (optional).</summary>
        public List<Guid> SelectedOrderIds { get; set; } = new();

        /// <summary>The merchant's parcels that can be attached (shown as checkboxes).</summary>
        public IReadOnlyList<OrderDto> LinkableParcels { get; set; } = new List<OrderDto>();
    }

    /// <summary>Role-aware pickup listing (active pipeline or history).</summary>
    public class PickupListViewModel
    {
        public IReadOnlyList<PickupDto> Pickups { get; set; } = new List<PickupDto>();
        public int Page { get; set; } = 1;
        public bool HasNextPage { get; set; }

        public string Title { get; set; } = "Pickups";
        public string Subtitle { get; set; } = "";

        /// <summary>Currently applied status filter (enum name) or null for all.</summary>
        public string? Status { get; set; }

        /// <summary>Whether the signed-in user may raise a pickup request.</summary>
        public bool CanRequest { get; set; }

        /// <summary>Whether the admin management columns/actions should show.</summary>
        public bool ShowRequester { get; set; }

        /// <summary>True on the history screen (terminal pickups).</summary>
        public bool IsHistory { get; set; }
    }

    /// <summary>Pickup details plus the actions available to the current role.</summary>
    public class PickupDetailsViewModel
    {
        public PickupDto Pickup { get; set; } = default!;

        /// <summary>Delivery agents available for assignment (admins only).</summary>
        public IReadOnlyList<RiderOption> Riders { get; set; } = new List<RiderOption>();

        /// <summary>Admin can schedule / assign a rider.</summary>
        public bool CanManage { get; set; }

        /// <summary>Admin or the assigned rider can confirm the collection.</summary>
        public bool CanConfirm { get; set; }

        /// <summary>The request can still be cancelled.</summary>
        public bool CanCancel { get; set; }

        /// <summary>Parcels attached to this pickup.</summary>
        public IReadOnlyList<OrderDto> LinkedParcels { get; set; } = new List<OrderDto>();
    }
}
