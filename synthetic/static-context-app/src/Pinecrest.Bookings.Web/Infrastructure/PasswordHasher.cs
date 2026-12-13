using System;
using System.Security.Cryptography;
using System.Text;

namespace Pinecrest.Bookings.Web.Infrastructure
{
    /// <summary>SHA-256 over salt + password, as lowercase hex. Kept as it was first written.</summary>
    public static class PasswordHasher
    {
        public static string Hash(string salt, string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(salt + password));
                var hex = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes)
                {
                    hex.Append(b.ToString("x2"));
                }

                return hex.ToString();
            }
        }

        public static string NewSalt()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 16);
        }

        public static bool Verify(string salt, string password, string expectedHash)
        {
            return string.Equals(Hash(salt, password ?? string.Empty), expectedHash, StringComparison.OrdinalIgnoreCase);
        }
    }
}
