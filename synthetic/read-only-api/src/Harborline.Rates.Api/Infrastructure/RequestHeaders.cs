using System;
using System.Globalization;
using System.Web;

namespace Harborline.Rates.Api.Infrastructure
{
    /// <summary>
    /// The API takes its inputs from request headers, not from the URL or a body.
    /// Controllers read them through this class.
    /// </summary>
    public static class RequestHeaders
    {
        public const string Origin = "X-Harborline-Origin";
        public const string Destination = "X-Harborline-Destination";
        public const string Container = "X-Harborline-Container";
        public const string Quantity = "X-Harborline-Quantity";
        public const string Client = "X-Harborline-Client";
        public const string Region = "X-Harborline-Region";
        public const string AsOf = "X-Harborline-AsOf";
        public const string Port = "X-Harborline-Port";

        public static string Get(string name)
        {
            var value = HttpContext.Current.Request.Headers[name];
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        public static string GetCode(string name)
        {
            var value = Get(name);
            return value == null ? null : value.ToUpperInvariant();
        }

        public static DateTime? GetDate(string name)
        {
            DateTime parsed;
            return DateTime.TryParseExact(Get(name), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                ? parsed
                : (DateTime?)null;
        }

        public static int? GetNumber(string name)
        {
            int parsed;
            return int.TryParse(Get(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : (int?)null;
        }
    }
}
