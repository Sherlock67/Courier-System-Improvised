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
    }
}
