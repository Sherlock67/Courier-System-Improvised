using Courier.BusinessLayer.Dtos;
using Courier.DataAccessLayer.Model;

namespace Courier.BusinessLayer.Common
{
    public static class MappingExtensions
    {
        public static UserDto ToDto(this User user) => new()
        {
            UserId = user.UserId,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Username = user.Username,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            RoleId = user.RoleId,
            Role = user.Role?.Name ?? string.Empty,
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAtUtc
        };

        public static RoleDto ToDto(this Role role) => new()
        {
            RoleId = role.RoleId,
            Name = role.Name,
            Description = role.Description
        };

        public static ActivityLogDto ToDto(this ActivityLog log) => new()
        {
            ActivityLogId = log.ActivityLogId,
            UserId = log.UserId,
            Username = log.User?.Username,
            Action = log.Action,
            Details = log.Details,
            IpAddress = log.IpAddress,
            CreatedAtUtc = log.CreatedAtUtc
        };

        public static MerchantDto ToDto(this Merchant m) => new()
        {
            MerchantId = m.MerchantId,
            UserId = m.UserId,
            BusinessName = m.BusinessName,
            ContactPerson = m.ContactPerson,
            BusinessEmail = m.BusinessEmail,
            BusinessPhone = m.BusinessPhone,
            BusinessAddress = m.BusinessAddress,
            IsApproved = m.IsApproved,
            Username = m.User?.Username ?? string.Empty,
            Email = m.User?.Email ?? string.Empty,
            IsActive = m.User?.IsActive ?? false,
            CreatedAtUtc = m.CreatedAtUtc
        };

        public static AddressDto ToDto(this CustomerAddress a) => new()
        {
            CustomerAddressId = a.CustomerAddressId,
            Label = a.Label,
            ContactName = a.ContactName,
            ContactPhone = a.ContactPhone,
            AddressLine1 = a.AddressLine1,
            AddressLine2 = a.AddressLine2,
            City = a.City,
            State = a.State,
            PostalCode = a.PostalCode,
            Country = a.Country,
            IsDefault = a.IsDefault
        };

        public static OrderDto ToDto(this Order o) => new()
        {
            OrderId = o.OrderId,
            OrderNumber = o.OrderNumber,
            CustomerId = o.CustomerId,
            CustomerName = o.Customer is null ? null : $"{o.Customer.FirstName} {o.Customer.LastName}".Trim(),
            MerchantId = o.MerchantId,
            MerchantName = o.Merchant?.BusinessName,
            RecipientName = o.RecipientName,
            RecipientPhone = o.RecipientPhone,
            DeliveryAddress = o.DeliveryAddress,
            ItemDescription = o.ItemDescription,
            Amount = o.Amount,
            CodAmount = o.CodAmount,
            Status = o.Status.ToString(),
            CreatedAtUtc = o.CreatedAtUtc
        };
    }
}
