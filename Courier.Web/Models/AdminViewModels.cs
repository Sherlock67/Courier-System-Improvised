using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Models
{
    /// <summary>Paged list of users with an optional role filter.</summary>
    public class AdminUserListViewModel
    {
        public IReadOnlyList<UserDto> Users { get; set; } = new List<UserDto>();
        public IEnumerable<SelectListItem> RoleOptions { get; set; } = new List<SelectListItem>();
        public int? RoleId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public bool HasNextPage { get; set; }
    }

    public class AdminCreateUserViewModel
    {
        [Required, MaxLength(100)]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Phone, MaxLength(30)]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required, MinLength(8), MaxLength(128)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please select a role.")]
        public int RoleId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public IEnumerable<SelectListItem> RoleOptions { get; set; } = new List<SelectListItem>();
    }

    public class AdminEditUserViewModel
    {
        public Guid UserId { get; set; }

        // Display-only (username/email are not editable here).
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = string.Empty;

        [Phone, MaxLength(30)]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Please select a role.")]
        public int RoleId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public IEnumerable<SelectListItem> RoleOptions { get; set; } = new List<SelectListItem>();
    }

    /// <summary>Paged activity-log viewer with an optional user filter.</summary>
    public class AdminActivityLogViewModel
    {
        public IReadOnlyList<ActivityLogDto> Logs { get; set; } = new List<ActivityLogDto>();
        public Guid? UserId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public bool HasNextPage { get; set; }
    }
}
