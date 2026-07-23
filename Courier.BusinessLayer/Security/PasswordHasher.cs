using System.Security.Cryptography;
using System.Text;

namespace Courier.BusinessLayer.Security
{
    public interface IPasswordHasher
    {
        void CreateHash(string password, out byte[] hash, out byte[] salt);
        bool Verify(string password, byte[] hash, byte[] salt);
    }

    /// <summary>
    /// HMACSHA512-based password hashing, matching the byte[] PasswordHash/PasswordSalt
    /// shape already present on the User entity. The salt is the randomly generated HMAC key.
    /// </summary>
    public class PasswordHasher : IPasswordHasher
    {
        public void CreateHash(string password, out byte[] hash, out byte[] salt)
        {
            using var hmac = new HMACSHA512();
            salt = hmac.Key;
            hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        }

        public bool Verify(string password, byte[] hash, byte[] salt)
        {
            if (hash is null || salt is null || salt.Length == 0)
                return false;

            using var hmac = new HMACSHA512(salt);
            var computed = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
            return CryptographicOperations.FixedTimeEquals(computed, hash);
        }
    }
}
