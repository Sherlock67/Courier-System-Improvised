using Courier.DataAccessLayer.Model;

namespace Courier.BusinessLayer.Security
{
    public interface ITokenService
    {
        /// <summary>Creates a signed JWT access token for the user, embedding the role claim.</summary>
        (string token, DateTime expiresAtUtc) CreateAccessToken(User user);

        /// <summary>Generates a cryptographically strong opaque refresh token (raw value).</summary>
        string CreateRefreshToken();

        /// <summary>Deterministically hashes a raw token for safe storage/lookup.</summary>
        string HashToken(string rawToken);
    }
}
