using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;

namespace Courier.Web.Models
{
    /// <summary>A customer's order plus the actions currently open to them on it.</summary>
    public class OrderDetailsViewModel
    {
        public OrderDto Order { get; set; } = default!;

        /// <summary>The order has not been collected yet, so the customer may still cancel it.</summary>
        public bool CanCancel { get; set; }

        /// <summary>The order is delivered, inside the return window, with no return already open.</summary>
        public bool CanRequestReturn { get; set; }

        /// <summary>The most recent return raised for this order, if any.</summary>
        public ParcelReturnDto? Return { get; set; }

        public int ReturnWindowDays { get; set; }
    }

    public class CancelOrderViewModel
    {
        public Guid Id { get; set; }

        [MaxLength(300)]
        [Display(Name = "Reason (optional)")]
        public string? Reason { get; set; }
    }
}
