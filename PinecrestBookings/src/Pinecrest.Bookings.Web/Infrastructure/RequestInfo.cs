using System;
using Ctx = System.Web.HttpContext;

namespace Pinecrest.Bookings.Web.Infrastructure
{
    /// <summary>Facts about the request in progress.</summary>
    public static class RequestInfo
    {
        public static string IpAddress
        {
            get
            {
                if (Ctx.Current == null)
                {
                    return "-";
                }

                var forwarded = Ctx.Current.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];
                return string.IsNullOrEmpty(forwarded) ? Ctx.Current.Request.UserHostAddress : forwarded.Split(',')[0].Trim();
            }
        }

        public static bool IsAjax
        {
            get { return Ctx.Current != null && Ctx.Current.Request.Headers["X-Requested-With"] == "XMLHttpRequest"; }
        }

        public static string UserAgent
        {
            get { return Ctx.Current != null ? Ctx.Current.Request.UserAgent ?? string.Empty : string.Empty; }
        }

        /// <summary>Scheme, host and application path, ending in a slash. Used to build links in emails and exports.</summary>
        public static string BaseUrl
        {
            get
            {
                var request = Ctx.Current.Request;
                var path = request.ApplicationPath ?? "/";
                return request.Url.GetLeftPart(UriPartial.Authority) + (path.EndsWith("/") ? path : path + "/");
            }
        }

        public static string MapPath(string virtualPath)
        {
            return Ctx.Current.Server.MapPath(virtualPath);
        }
    }
}
