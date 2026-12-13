using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Script.Serialization;

namespace Tidewater.Platform
{
    /// <summary>
    /// Central sign-on by ticket: the browser is sent to the sign-on site, comes back with a one-time
    /// ticket in the query string, and this class asks the sign-on site who the ticket belongs to.
    /// </summary>
    internal static class SignOnClient
    {
        public const string TicketParameter = "ticket";

        public static string LoginUrl(string returnUrl)
        {
            return PlatformConfig.SignOnUrl + "/login?service=" + HttpUtility.UrlEncode(returnUrl);
        }

        public static string LogoutUrl(string returnUrl)
        {
            return PlatformConfig.SignOnUrl + "/logout?service=" + HttpUtility.UrlEncode(returnUrl);
        }

        /// <summary>Returns the user name the ticket was issued to, or null when the ticket is not valid.</summary>
        public static string Validate(string ticket, string serviceUrl)
        {
            var url = PlatformConfig.SignOnUrl + "/validate?ticket=" + HttpUtility.UrlEncode(ticket)
                + "&service=" + HttpUtility.UrlEncode(serviceUrl);

            string body;
            try
            {
                body = ServiceCaller.Get(url);
            }
            catch (Exception ex)
            {
                ErrorReporter.Report(ex, "Ticket validation call failed");
                return null;
            }

            var document = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
            object valid;
            object user;
            if (document == null || !document.TryGetValue("valid", out valid) || !(valid is bool) || !(bool)valid)
            {
                return null;
            }

            return document.TryGetValue("user", out user) && user != null ? user.ToString() : null;
        }

        /// <summary>The current URL without the ticket, which is what the ticket was issued for.</summary>
        public static string ServiceUrl(HttpRequest request)
        {
            var builder = new UriBuilder(request.Url);
            var query = HttpUtility.ParseQueryString(request.Url.Query);
            query.Remove(TicketParameter);
            builder.Query = query.ToString();
            return builder.Uri.AbsoluteUri;
        }
    }
}
