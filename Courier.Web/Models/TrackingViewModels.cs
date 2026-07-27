using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;

namespace Courier.Web.Models
{
    /// <summary>Backs the customer's "track your parcel" search page.</summary>
    public class TrackingSearchViewModel
    {
        [Required(ErrorMessage = "Enter a tracking number.")]
        [MaxLength(30)]
        [Display(Name = "Tracking number")]
        public string? TrackingNumber { get; set; }

        /// <summary>The customer's parcels still on the road — one click to track each.</summary>
        public IReadOnlyList<OrderDto> ActiveParcels { get; set; } = new List<OrderDto>();
    }
}
