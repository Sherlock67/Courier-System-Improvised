using System.ComponentModel.DataAnnotations;
using Courier.BusinessLayer.Dtos;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Courier.Web.Models
{
    // ---------- Merchant ----------

    public class MerchantRegisterViewModel
    {
        [Required, MaxLength(200)]
        [Display(Name = "Business name")]
        public string BusinessName { get; set; } = string.Empty;

        [MaxLength(150)]
        [Display(Name = "Contact person")]
        public string? ContactPerson { get; set; }

        [EmailAddress, MaxLength(256)]
        [Display(Name = "Business email")]
        public string? BusinessEmail { get; set; }

        [Phone, MaxLength(30)]
        [Display(Name = "Business phone")]
        public string? BusinessPhone { get; set; }

        [MaxLength(300)]
        [Display(Name = "Business address")]
        public string? BusinessAddress { get; set; }

        // Login account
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
    }

    public class MerchantEditViewModel
    {
        [Required, MaxLength(200)]
        [Display(Name = "Business name")]
        public string BusinessName { get; set; } = string.Empty;

        [MaxLength(150)]
        [Display(Name = "Contact person")]
        public string? ContactPerson { get; set; }

        [EmailAddress, MaxLength(256)]
        [Display(Name = "Business email")]
        public string? BusinessEmail { get; set; }

        [Phone, MaxLength(30)]
        [Display(Name = "Business phone")]
        public string? BusinessPhone { get; set; }

        [MaxLength(300)]
        [Display(Name = "Business address")]
        public string? BusinessAddress { get; set; }
    }

    public class MerchantDashboardViewModel
    {
        public MerchantDto Merchant { get; set; } = default!;
        public IReadOnlyList<OrderDto> RecentOrders { get; set; } = new List<OrderDto>();
    }

    public class MerchantOrdersViewModel
    {
        public IReadOnlyList<OrderDto> Orders { get; set; } = new List<OrderDto>();
        public int Page { get; set; } = 1;
        public bool HasNextPage { get; set; }
    }

    public class MerchantCreateOrderViewModel
    {
        [Required]
        [Display(Name = "Customer")]
        public Guid CustomerId { get; set; }

        [Required, MaxLength(150)]
        [Display(Name = "Recipient name")]
        public string RecipientName { get; set; } = string.Empty;

        [Phone, MaxLength(30)]
        [Display(Name = "Recipient phone")]
        public string RecipientPhone { get; set; } = string.Empty;

        [Required, MaxLength(400)]
        [Display(Name = "Delivery address")]
        public string DeliveryAddress { get; set; } = string.Empty;

        [MaxLength(200)]
        [Display(Name = "Item description")]
        public string? ItemDescription { get; set; }

        [Range(0, 1_000_000)]
        public decimal Amount { get; set; }

        [Range(0, 1_000_000)]
        [Display(Name = "COD amount")]
        public decimal CodAmount { get; set; }

        public IEnumerable<SelectListItem> CustomerOptions { get; set; } = new List<SelectListItem>();
    }

    // ---------- Customer address book ----------

    public class AddressFormViewModel
    {
        public Guid? CustomerAddressId { get; set; }

        [Required, MaxLength(50)]
        public string Label { get; set; } = string.Empty;

        [MaxLength(150)]
        [Display(Name = "Contact name")]
        public string? ContactName { get; set; }

        [Phone, MaxLength(30)]
        [Display(Name = "Contact phone")]
        public string? ContactPhone { get; set; }

        [Required, MaxLength(200)]
        [Display(Name = "Address line 1")]
        public string AddressLine1 { get; set; } = string.Empty;

        [MaxLength(200)]
        [Display(Name = "Address line 2")]
        public string? AddressLine2 { get; set; }

        [Required, MaxLength(100)]
        public string City { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? State { get; set; }

        [MaxLength(20)]
        [Display(Name = "Postal code")]
        public string? PostalCode { get; set; }

        [Required, MaxLength(100)]
        public string Country { get; set; } = string.Empty;

        [Display(Name = "Set as default")]
        public bool IsDefault { get; set; }
    }

    // ---------- Customer order booking / history ----------

    public class OrderBookViewModel
    {
        [Required, MaxLength(150)]
        [Display(Name = "Recipient name")]
        public string RecipientName { get; set; } = string.Empty;

        [Phone, MaxLength(30)]
        [Display(Name = "Recipient phone")]
        public string RecipientPhone { get; set; } = string.Empty;

        [Required, MaxLength(400)]
        [Display(Name = "Delivery address")]
        public string DeliveryAddress { get; set; } = string.Empty;

        [MaxLength(200)]
        [Display(Name = "Item description")]
        public string? ItemDescription { get; set; }

        [Range(0, 1_000_000)]
        public decimal Amount { get; set; }

        [Range(0, 1_000_000)]
        [Display(Name = "COD amount")]
        public decimal CodAmount { get; set; }

        /// <summary>Address-book entries to quickly fill the delivery address.</summary>
        public IEnumerable<SelectListItem> SavedAddresses { get; set; } = new List<SelectListItem>();
    }

    public class CustomerOrdersViewModel
    {
        public IReadOnlyList<OrderDto> Orders { get; set; } = new List<OrderDto>();
        public int Page { get; set; } = 1;
        public bool HasNextPage { get; set; }
    }

    // ---------- Admin customer search ----------

    public class CustomerSearchViewModel
    {
        public string? Query { get; set; }
        public IReadOnlyList<CustomerListItemDto> Results { get; set; } = new List<CustomerListItemDto>();
        public int Page { get; set; } = 1;
        public bool HasNextPage { get; set; }
    }

    public class CustomerDetailViewModel
    {
        public UserDto Customer { get; set; } = default!;
        public IReadOnlyList<OrderDto> Orders { get; set; } = new List<OrderDto>();
        public IReadOnlyList<AddressDto> Addresses { get; set; } = new List<AddressDto>();
    }
}
