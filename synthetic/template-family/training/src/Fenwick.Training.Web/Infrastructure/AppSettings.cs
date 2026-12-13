using System.Configuration;

namespace Fenwick.Training.Web.Infrastructure
{
    /// <summary>Typed access to the appSettings in Web.config. Part of the Fenwick starter.</summary>
    public static class AppSettings
    {
        public static string Environment { get { return Get("Training:Environment", "Local"); } }
        public static string ExportFolder { get { return Get("Training:ExportFolder", "~/App_Data/exports"); } }
        public static string SupportEmail { get { return Get("Training:SupportEmail", "learning@fenwick.example"); } }

        public static int PageSize
        {
            get
            {
                int value;
                return int.TryParse(Get("Training:PageSize", "25"), out value) ? value : 25;
            }
        }

        private static string Get(string key, string fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
