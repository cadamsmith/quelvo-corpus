using System.Collections.Generic;
using System.Web.Optimization;

namespace Pinecrest.Bookings.Web
{
    public class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new ScriptBundle("~/bundles/jquery").Include("~/Scripts/jquery-{version}.js"));
            bundles.Add(new ScriptBundle("~/bundles/knockout").Include("~/Scripts/knockout-{version}.js"));

            // The application scripts depend on each other, so they are listed in load order and the
            // bundle is told not to re-sort them.
            var app = new ScriptBundle("~/bundles/app").Include(
                "~/Scripts/app/namespace.js",
                "~/Scripts/app/util.js",
                "~/Scripts/app/api.js",
                "~/Scripts/app/models/booking.js",
                "~/Scripts/app/models/member.js",
                "~/Scripts/app/pages/calendar.js",
                "~/Scripts/app/pages/bookingform.js",
                "~/Scripts/app/pages/members.js",
                "~/Scripts/app/pages/rooms.js",
                "~/Scripts/app/start.js");
            app.Orderer = new AsListedOrderer();
            bundles.Add(app);

            bundles.Add(new StyleBundle("~/Content/css").Include("~/Content/reset.css", "~/Content/site.css", "~/Content/calendar.css"));
        }

        private class AsListedOrderer : IBundleOrderer
        {
            public IEnumerable<BundleFile> OrderFiles(BundleContext context, IEnumerable<BundleFile> files)
            {
                return files;
            }
        }
    }
}
