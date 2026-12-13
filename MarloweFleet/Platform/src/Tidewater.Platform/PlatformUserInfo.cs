using System;
using System.Collections.Generic;
using System.Linq;

namespace Tidewater.Platform
{
    /// <summary>What the roles service knows about the signed-in user for this application.</summary>
    [Serializable]
    public class PlatformUserInfo
    {
        public PlatformUserInfo(string userName, string displayName, string department, IEnumerable<string> roles)
        {
            UserName = userName;
            DisplayName = string.IsNullOrEmpty(displayName) ? userName : displayName;
            Department = department ?? string.Empty;
            Roles = (roles ?? Enumerable.Empty<string>()).ToArray();
        }

        public string UserName { get; private set; }

        public string DisplayName { get; private set; }

        public string Department { get; private set; }

        public string[] Roles { get; private set; }

        public bool IsInRole(string role)
        {
            return Roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
        }

        public static PlatformUserInfo Anonymous()
        {
            return new PlatformUserInfo(string.Empty, "Guest", string.Empty, new string[0]);
        }
    }
}
