using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Fenwick.Visitors.Web.Data;
using Fenwick.Visitors.Web.Infrastructure;

namespace Fenwick.Visitors.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly VisitorsEntities db;

        public HomeController(VisitorsEntities db)
        {
            this.db = db;
        }

        public ActionResult Index()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var visits = db.Visits
                .Include(v => v.Visitor)
                .Include(v => v.Host)
                .Include(v => v.Site)
                .Where(v => v.ExpectedOn >= today && v.ExpectedOn < tomorrow)
                .OrderBy(v => v.ExpectedOn)
                .ToList();
            ViewBag.DefaultSite = AppSettings.DefaultSite;
            return View(visits);
        }

        public ActionResult About()
        {
            ViewBag.Message = "Visitor sign-in and badges for Fenwick sites.";
            return View();
        }
    }
}
