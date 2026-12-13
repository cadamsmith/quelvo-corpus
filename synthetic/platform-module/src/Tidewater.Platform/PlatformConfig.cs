using System;
using System.Configuration;

namespace Tidewater.Platform
{
    /// <summary>
    /// Reads the platform settings every consuming application puts in its Web.config appSettings.
    /// </summary>
    public static class PlatformConfig
    {
        public static string ApplicationCode
        {
            get { return Required("Platform:ApplicationCode"); }
        }

        public static string SignOnUrl
        {
            get { return Required("Platform:SignOnUrl").TrimEnd('/'); }
        }

        public static string RolesServiceUrl
        {
            get { return Required("Platform:RolesServiceUrl").TrimEnd('/'); }
        }

        public static string LayoutServiceUrl
        {
            get { return Optional("Platform:LayoutServiceUrl", string.Empty).TrimEnd('/'); }
        }

        public static string ErrorServiceUrl
        {
            get { return Optional("Platform:ErrorServiceUrl", string.Empty).TrimEnd('/'); }
        }

        /// <summary>Path prefixes that never require sign-on, separated by semicolons.</summary>
        public static string[] AnonymousPaths
        {
            get
            {
                return Optional("Platform:AnonymousPaths", "/Content;/Scripts;/favicon.ico;/elmah.axd")
                    .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            }
        }

        public static int RoleCacheMinutes
        {
            get { return Number("Platform:RoleCacheMinutes", 15); }
        }

        public static int ServiceTimeoutMilliseconds
        {
            get { return Number("Platform:ServiceTimeoutMs", 5000); }
        }

        public static bool Enabled
        {
            get { return !string.Equals(Optional("Platform:Enabled", "true"), "false", StringComparison.OrdinalIgnoreCase); }
        }

        private static string Required(string key)
        {
            var value = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrEmpty(value))
            {
                throw new ConfigurationErrorsException("Tidewater.Platform needs the appSetting '" + key + "'.");
            }

            return value;
        }

        private static string Optional(string key, string fallback)
        {
            var value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private static int Number(string key, int fallback)
        {
            int parsed;
            return int.TryParse(ConfigurationManager.AppSettings[key], out parsed) ? parsed : fallback;
        }
    }
}
