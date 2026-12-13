using System;
using System.Configuration;
using System.Web;

namespace Pinecrest.Bookings.Web.Infrastructure
{
    public static class SiteSettings
    {
        public static string CentreName
        {
            get { return ConfigurationManager.AppSettings["Pinecrest:CentreName"] ?? "Pinecrest Community Centre"; }
        }

        public static int OpeningHour
        {
            get { return Number("Pinecrest:OpeningHour", 8); }
        }

        public static int ClosingHour
        {
            get { return Number("Pinecrest:ClosingHour", 22); }
        }

        public static int SlotMinutes
        {
            get { return Number("Pinecrest:SlotMinutes", 30); }
        }

        public static int MaxFailedSignIns
        {
            get { return Number("Pinecrest:MaxFailedSignIns", 5); }
        }

        public static string ActivityLogPath
        {
            get { return ConfigurationManager.AppSettings["Pinecrest:ActivityLog"] ?? "~/App_Data/activity.log"; }
        }

        /// <summary>Shown in the footer so support can tell which build and server answered.</summary>
        public static string BuildLabel
        {
            get
            {
                var version = typeof(SiteSettings).Assembly.GetName().Version;
#if DEBUG
                var debugging = HttpContext.Current != null && HttpContext.Current.IsDebuggingEnabled;
                return version + " (debug build" + (debugging ? ", debugging on" : string.Empty) + ") on " + Environment.MachineName;
#else
                return version.ToString();
#endif
            }
        }

        private static int Number(string key, int fallback)
        {
            int parsed;
            return int.TryParse(ConfigurationManager.AppSettings[key], out parsed) ? parsed : fallback;
        }
    }
}
