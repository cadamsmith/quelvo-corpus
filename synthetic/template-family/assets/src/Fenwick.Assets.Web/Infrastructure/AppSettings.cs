using System.Configuration;

namespace Fenwick.Assets.Web.Infrastructure
{
    /// <summary>Typed access to the appSettings in Web.config. Part of the Fenwick starter.</summary>
    public static class AppSettings
    {
        public static string Environment { get { return Get("Assets:Environment", "Local"); } }
        public static string ExportFolder { get { return Get("Assets:ExportFolder", "~/App_Data/exports"); } }
        public static string SupportEmail { get { return Get("Assets:SupportEmail", "assets@fenwick.example"); } }

        public static int PageSize
        {
            get
            {
                int value;
                return int.TryParse(Get("Assets:PageSize", "25"), out value) ? value : 25;
            }
        }

        private static string Get(string key, string fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
