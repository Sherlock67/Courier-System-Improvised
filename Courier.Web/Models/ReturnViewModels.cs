using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Models
{
    public class ReturnListViewModel
    {
        public IReadOnlyList<ParcelReturnDto> Returns { get; set; } = new List<ParcelReturnDto>();
        public int Page { get; set; } = 1;
        public bool HasNextPage { get; set; }
        public string? Status { get; set; }
        public string Title { get; set; } = "Returns";
        public string Subtitle { get; set; } = "";
    }

    public class ReturnRequestViewModel
    {
        public Guid OrderId { get; set; }
        public OrderDto? Order { get; set; }

        [Required]
        [Display(Name = "Return reason")]
        public string Reason { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        public IEnumerable<SelectListItem> ReasonOptions { get; set; } = new List<SelectListItem>();
    }

    public class ReturnDetailsViewModel
    {
        public ParcelReturnDto Return { get; set; } = default!;
        public IEnumerable<SelectListItem> AgentOptions { get; set; } = new List<SelectListItem>();

        /// <summary>Admin can approve/reject a requested return.</summary>
        public bool CanReview { get; set; }

        /// <summary>Admin or the assigned agent can complete an approved return.</summary>
        public bool CanComplete { get; set; }
    }
}
