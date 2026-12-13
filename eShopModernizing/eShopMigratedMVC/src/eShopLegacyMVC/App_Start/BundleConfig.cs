using Microsoft.Extensions.DependencyInjection;
using WebOptimizer;

namespace eShopLegacyMVC
{
    // System.Web.Optimization is gone; WebOptimizer serves the same bundle URLs, so pages and recorded
    // requests for /bundles/* and /Content/css keep working. Files are listed explicitly where legacy used
    // {version} or a wildcard, to show which files were served (legacy picked them from the Scripts folder).
    public static class BundleConfig
    {
        public static void RegisterBundles(IAssetPipeline bundles)
        {
            // Was "~/Scripts/jquery-{version}.js".
            bundles.AddJavaScriptBundle("/bundles/jquery", "Scripts/jquery-3.3.1.js");

            // Was "~/Scripts/jquery.validate*".
            bundles.AddJavaScriptBundle("/bundles/jqueryval",
                "Scripts/jquery.validate.js",
                "Scripts/jquery.validate.unobtrusive.js");

            // Was "~/Scripts/modernizr-*", which matches both copies in the folder.
            bundles.AddJavaScriptBundle("/bundles/modernizr",
                "Scripts/modernizr-2.6.2.js",
                "Scripts/modernizr-2.8.3.js");

            bundles.AddJavaScriptBundle("/bundles/bootstrap",
                "Scripts/bootstrap.js",
                "Scripts/respond.js");

            // Legacy named "~/Content/site.css"; the file is Site.css. Windows did not care; Linux would.
            bundles.AddCssBundle("/Content/css",
                "Content/bootstrap.css",
                "Content/custom.css",
                "Content/base.css",
                "Content/Site.css");
        }
    }
}
