using System.Security.Claims;

namespace Courier.api.Security
{
    /// <summary>Helpers to read the authenticated principal set up by JWT bearer auth.</summary>
    public static class CurrentUserExtensions
    {
        public static Guid? GetUserId(this ClaimsPrincipal principal)
        {
            var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? principal.FindFirstValue("sub");
            return Guid.TryParse(raw, out var id) ? id : null;
        }

        public static string? GetUsername(this ClaimsPrincipal principal)
            => principal.FindFirstValue(ClaimTypes.Name);

        public static string? GetRole(this ClaimsPrincipal principal)
            => principal.FindFirstValue(ClaimTypes.Role);
    }
}
