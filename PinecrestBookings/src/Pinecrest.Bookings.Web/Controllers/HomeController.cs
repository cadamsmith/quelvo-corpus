using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Infrastructure;

namespace Pinecrest.Bookings.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly BookingsEntities db;

        public HomeController(BookingsEntities db)
        {
            this.db = db;
        }

        public ActionResult Index()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var nextWeek = today.AddDays(7);

            ViewBag.TodayCount = db.Bookings.Count(b => b.StartsAt >= today && b.StartsAt < tomorrow && b.Status != "Cancelled");
            ViewBag.WeekCount = db.Bookings.Count(b => b.StartsAt >= today && b.StartsAt < nextWeek && b.Status != "Cancelled");
            ViewBag.TentativeCount = db.Bookings.Count(b => b.StartsAt >= today && b.Status == "Tentative");
            ViewBag.Availability = db.usp_RoomAvailability(today).ToList();
            ViewBag.RecentRooms = Session["RecentRooms"] as List<string> ?? new List<string>();
            return View();
        }

        [AllowAnonymous]
        public ActionResult About()
        {
            ViewBag.Build = SiteSettings.BuildLabel;
            return View();
        }

        /// <summary>Answers "is the site and its database up" for the monitoring probe.</summary>
        [AllowAnonymous]
        public ContentResult Ping()
        {
            var rooms = db.Rooms.Count(r => r.IsActive);
            return Content("ok rooms=" + rooms + " from=" + RequestInfo.IpAddress, "text/plain");
        }
    }
}
