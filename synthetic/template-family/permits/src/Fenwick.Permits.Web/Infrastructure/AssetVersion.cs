using System.Configuration;

namespace Fenwick.Permits.Web.Infrastructure
{
    /// <summary>Appended to script and style URLs so browsers fetch new copies after a release.</summary>
    public static class AssetVersion
    {
        public static string Value
        {
            get { return ConfigurationManager.AppSettings["AssetVersion"] ?? "1"; }
        }
    }
}
