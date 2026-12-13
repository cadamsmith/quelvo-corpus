using System;
using System.Security.Cryptography;
using System.Text;

namespace Larkspur.Helpdesk.Web.Code
{
    public static class Security
    {
        public const string AgentRole = "Agent";
        public const string LeadRole = "Lead";

        /// <summary>SHA-256 over salt + password, as lowercase hex.</summary>
        public static string HashPassword(string salt, string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(salt + password));
                return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
