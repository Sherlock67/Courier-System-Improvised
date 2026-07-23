using System.ComponentModel.DataAnnotations;

namespace Courier.BusinessLayer.Dtos
{
    public record UserDto
    {
        public Guid UserId { get; init; }
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string Username { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string PhoneNumber { get; init; } = string.Empty;
        public int RoleId { get; init; }
        public string Role { get; init; } = string.Empty;
        public bool IsActive { get; init; }
        public DateTime CreatedAtUtc { get; init; }
    }

    public record RoleDto
    {
        public int RoleId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
    }

    /// <summary>Admin-side creation of a user with an explicit role.</summary>
    public record CreateUserRequest
    {
        [Required, MaxLength(100)] public string FirstName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string Username { get; init; } = string.Empty;
        [Required, EmailAddress, MaxLength(256)] public string Email { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string PhoneNumber { get; init; } = string.Empty;
        [Required, MinLength(8), MaxLength(128)] public string Password { get; init; } = string.Empty;
        [Range(1, int.MaxValue)] public int RoleId { get; init; }
        public bool IsActive { get; init; } = true;
    }

    /// <summary>Admin-side update of another user's details, role and active state.</summary>
    public record UpdateUserRequest
    {
        [Required, MaxLength(100)] public string FirstName { get; init; } = string.Empty;
        [Required, MaxLength(100)] public string LastName { get; init; } = string.Empty;
        [Phone, MaxLength(30)] public string PhoneNumber { get; init; } = string.Empty;
        [Range(1, int.MaxValue)] public int RoleId { get; init; }
        public bool IsActive { get; init; }
    }

    public record ChangeRoleRequest
    {
        [Range(1, int.MaxValue)] public int RoleId { get; init; }
    }
}
