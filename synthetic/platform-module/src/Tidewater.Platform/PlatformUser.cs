using System;
using System.Linq;
using System.Web;

namespace Tidewater.Platform
{
    /// <summary>
    /// Static access to the signed-in user. Every Tidewater application calls this from controllers,
    /// views and helpers. It only works inside a request that went through <see cref="PlatformModule"/>.
    /// </summary>
    public static class PlatformUser
    {
        internal const string ItemsKey = "Tidewater.Platform.User";

        public static PlatformUserInfo Current
        {
            get
            {
                var context = HttpContext.Current;
                if (context == null)
                {
                    return PlatformUserInfo.Anonymous();
                }

                return context.Items[ItemsKey] as PlatformUserInfo ?? PlatformUserInfo.Anonymous();
            }
        }

        public static bool IsAuthenticated
        {
            get
            {
                var context = HttpContext.Current;
                return context != null && context.User != null && context.User.Identity.IsAuthenticated;
            }
        }

        public static string UserName
        {
            get { return Current.UserName; }
        }

        public static string DisplayName
        {
            get { return Current.DisplayName; }
        }

        public static string Department
        {
            get { return Current.Department; }
        }

        public static bool IsInRole(string role)
        {
            return Current.IsInRole(role);
        }

        public static bool HasAnyRole(params string[] roles)
        {
            var current = Current;
            return roles.Any(current.IsInRole);
        }

        /// <summary>Ends the request with 403 when the user lacks the role.</summary>
        public static void RequireRole(string role)
        {
            if (!IsInRole(role))
            {
                throw new HttpException(403, "The role '" + role + "' is required.");
            }
        }

        /// <summary>The address of the machine that made the request, honouring the proxy header.</summary>
        public static string ClientAddress
        {
            get
            {
                var context = HttpContext.Current;
                if (context == null)
                {
                    return string.Empty;
                }

                var forwarded = context.Request.Headers["X-Forwarded-For"];
                if (!string.IsNullOrEmpty(forwarded))
                {
                    return forwarded.Split(',')[0].Trim();
                }

                return context.Request.UserHostAddress ?? string.Empty;
            }
        }
    }
}
