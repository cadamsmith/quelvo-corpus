using System;
using System.Web;
using System.Web.Caching;

namespace Tidewater.Platform
{
    /// <summary>
    /// The shared page header and footer. The HTML is fetched from the layout service while a page
    /// renders, and cached, so every Tidewater application shows the same chrome.
    /// </summary>
    public static class PlatformLayout
    {
        private const string FallbackHeader = "<div class=\"tw-header\"><span class=\"tw-brand\">Tidewater</span></div>";
        private const string FallbackFooter = "<div class=\"tw-footer\">Tidewater Shared Services</div>";

        public static IHtmlString Header()
        {
            return new HtmlString(Fragment("header", FallbackHeader));
        }

        public static IHtmlString Footer()
        {
            return new HtmlString(Fragment("footer", FallbackFooter));
        }

        /// <summary>A sign-out link that also ends the central session.</summary>
        public static IHtmlString SignOutLink(string text)
        {
            var context = HttpContext.Current;
            var home = context != null ? context.Request.Url.GetLeftPart(UriPartial.Authority) + context.Request.ApplicationPath : "/";
            var url = HttpUtility.HtmlAttributeEncode(SignOnClient.LogoutUrl(home));
            return new HtmlString("<a class=\"tw-signout\" href=\"" + url + "\">" + HttpUtility.HtmlEncode(text) + "</a>");
        }

        private static string Fragment(string name, string fallback)
        {
            var serviceUrl = PlatformConfig.LayoutServiceUrl;
            if (string.IsNullOrEmpty(serviceUrl))
            {
                return fallback;
            }

            var cacheKey = "Tidewater.Platform.Layout:" + name;
            var cached = HttpRuntime.Cache[cacheKey] as string;
            if (cached != null)
            {
                return cached;
            }

            string html;
            try
            {
                html = ServiceCaller.Get(serviceUrl + "/" + name + "?app=" + HttpUtility.UrlEncode(PlatformConfig.ApplicationCode));
            }
            catch (Exception ex)
            {
                ErrorReporter.Report(ex, "Layout fragment '" + name + "' could not be fetched");
                return fallback;
            }

            HttpRuntime.Cache.Insert(cacheKey, html, null, DateTime.UtcNow.AddMinutes(10), Cache.NoSlidingExpiration);
            return html;
        }
    }
}
