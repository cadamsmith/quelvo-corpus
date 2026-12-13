using Microsoft.Extensions.DependencyInjection;
using WebOptimizer;

namespace eShopLegacyWebForms
{
    // System.Web.Optimization is gone; WebOptimizer serves the bundle URLs the pages still use.
    // Legacy also registered ~/bundles/WebFormsJs and ~/bundles/MsAjaxJs (the Web Forms and ASP.NET AJAX client
    // runtime) and a ScriptManager mapping for respond.js. The rewritten pages need neither runtime, so those two
    // bundles are not served; respond.js is a plain script tag in the layout.
    public static class BundleConfig
    {
        public static void RegisterBundles(IAssetPipeline bundles)
        {
            // Was "~/Scripts/modernizr-*"; this app's Scripts folder holds only 2.8.3.
            bundles.AddJavaScriptBundle("/bundles/modernizr", "Scripts/modernizr-2.8.3.js");

            // Same files and order as legacy's BundleConfig. Its Bundle.config also declared ~/Content/css with
            // bootstrap.css and Site.css; the bundle registered in code is the one kept here.
            bundles.AddCssBundle("/Content/css",
                "Content/bootstrap.css",
                "Content/custom.css",
                "Content/base.css",
                "Content/site.css");
        }
    }
}
