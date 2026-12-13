using System.Web;
using System.Web.Optimization;

namespace Fenwick.Training.Web
{
    public class BundleConfig
    {
        // For more information on bundling, visit https://go.microsoft.com/fwlink/?LinkId=301862
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.UseCdn = true;

            var jquery = new ScriptBundle("~/bundles/jquery", "https://ajax.aspnetcdn.com/ajax/jQuery/jquery-3.3.1.min.js")
                .Include("~/Scripts/jquery-{version}.js");
            jquery.CdnFallbackExpression = "window.jQuery";
            bundles.Add(jquery);

            bundles.Add(new ScriptBundle("~/bundles/jqueryval").Include(
                        "~/Scripts/jquery.validate*"));

            // Use the development version of Modernizr to develop with and learn from. Then, when you're
            // ready for production, use the build tool at https://modernizr.com to pick only the tests you need.
            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(
                        "~/Scripts/modernizr-*"));

            bundles.Add(new ScriptBundle("~/bundles/bootstrap").Include(
                      "~/Scripts/bootstrap.js"));

            // Pages scripts depend on site.js, so the order is kept as listed.
            var site = new ScriptBundle("~/bundles/site").Include(
                      "~/Scripts/app/site.js",
                      "~/Scripts/app/forms.js",
                      "~/Scripts/app/reports.js");
            site.Orderer = new AsIsBundleOrderer();
            bundles.Add(site);

            bundles.Add(new StyleBundle("~/Content/css").Include(
                      "~/Content/bootstrap.css",
                      "~/Content/Site.css"));

#if !DEBUG
            BundleTable.EnableOptimizations = true;
#endif
        }

        private class AsIsBundleOrderer : IBundleOrderer
        {
            public System.Collections.Generic.IEnumerable<BundleFile> OrderFiles(BundleContext context, System.Collections.Generic.IEnumerable<BundleFile> files)
            {
                return files;
            }
        }
    }
}
