using System;
using System.Globalization;

namespace Marlowe.Fleet.Web.Helpers
{
    public static class Formats
    {
        public const string DateFormat = "dd/MM/yyyy";
        public const string DateTimeFormat = "dd/MM/yyyy HH:mm";

        public static string Short(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString(DateFormat) : string.Empty;
        }

        public static string Long(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString(DateTimeFormat) : string.Empty;
        }

        public static string Money(decimal value)
        {
            return value.ToString("N2");
        }

        public static DateTime? ParseDate(string text)
        {
            DateTime parsed;
            return DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                ? parsed
                : (DateTime?)null;
        }
    }
}
