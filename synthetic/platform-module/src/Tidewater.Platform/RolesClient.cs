using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Caching;
using System.Web.Script.Serialization;

namespace Tidewater.Platform
{
    /// <summary>
    /// Asks the central roles service which roles a user holds in this application.
    /// The call is made during the request and the answer is cached in the application cache.
    /// </summary>
    internal static class RolesClient
    {
        public static PlatformUserInfo Lookup(string userName)
        {
            var cacheKey = "Tidewater.Platform.Roles:" + userName.ToLowerInvariant();
            var cached = HttpRuntime.Cache[cacheKey] as PlatformUserInfo;
            if (cached != null)
            {
                return cached;
            }

            PlatformUserInfo info;
            try
            {
                var url = PlatformConfig.RolesServiceUrl
                    + "/applications/" + HttpUtility.UrlEncode(PlatformConfig.ApplicationCode)
                    + "/users/" + HttpUtility.UrlEncode(userName);
                info = Parse(userName, ServiceCaller.Get(url));
            }
            catch (Exception ex)
            {
                // A user with no roles is safer than a failed request: pages hide what needs a role.
                ErrorReporter.Report(ex, "Role lookup failed for " + userName);
                return new PlatformUserInfo(userName, userName, string.Empty, new string[0]);
            }

            HttpRuntime.Cache.Insert(
                cacheKey,
                info,
                null,
                DateTime.UtcNow.AddMinutes(PlatformConfig.RoleCacheMinutes),
                Cache.NoSlidingExpiration);
            return info;
        }

        public static void Forget(string userName)
        {
            HttpRuntime.Cache.Remove("Tidewater.Platform.Roles:" + userName.ToLowerInvariant());
        }

        internal static PlatformUserInfo Parse(string userName, string json)
        {
            var serializer = new JavaScriptSerializer();
            var document = serializer.Deserialize<Dictionary<string, object>>(json) ?? new Dictionary<string, object>();

            var roles = new List<string>();
            object rawRoles;
            if (document.TryGetValue("roles", out rawRoles) && rawRoles is IEnumerable && !(rawRoles is string))
            {
                roles.AddRange(((IEnumerable)rawRoles).Cast<object>().Where(r => r != null).Select(r => r.ToString()));
            }

            return new PlatformUserInfo(userName, Text(document, "displayName"), Text(document, "department"), roles);
        }

        private static string Text(IDictionary<string, object> document, string key)
        {
            object value;
            return document.TryGetValue(key, out value) && value != null ? value.ToString() : null;
        }
    }
}
