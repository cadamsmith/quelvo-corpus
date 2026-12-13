using System.Configuration;

namespace Fenwick.Visitors.Web.Infrastructure
{
    /// <summary>Typed access to the appSettings in Web.config. Part of the Fenwick starter.</summary>
    public static class AppSettings
    {
        public static string Environment { get { return Get("Visitors:Environment", "Local"); } }
        public static string ExportFolder { get { return Get("Visitors:ExportFolder", "~/App_Data/exports"); } }
        public static string SupportEmail { get { return Get("Visitors:SupportEmail", "facilities@fenwick.example"); } }
        public static string DefaultSite { get { return Get("Visitors:DefaultSite", "Head Office"); } }

        public static int PageSize
        {
            get
            {
                int value;
                return int.TryParse(Get("Visitors:PageSize", "25"), out value) ? value : 25;
            }
        }

        private static string Get(string key, string fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
