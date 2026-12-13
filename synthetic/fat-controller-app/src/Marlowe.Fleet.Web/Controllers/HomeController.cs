using System;
using System.Linq;
using System.Web.Mvc;
using Marlowe.Fleet.Web.Data;
using Marlowe.Fleet.Web.Helpers;
using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly FleetEntities db = new FleetEntities();

        public ActionResult Index()
        {
            ViewBag.DisplayName = PlatformUser.DisplayName;
            ViewBag.CanManage = Access.CanManage();
            return View();
        }

        public JsonResult DashboardCounts()
        {
            var counts = db.usp_FleetDashboardCounts().FirstOrDefault();
            return Json(new { success = counts != null, data = counts }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult MyWorkOrders()
        {
            var userName = PlatformUser.UserName;
            var rows = db.WorkOrders
                .Where(w => w.Technician.UserName == userName && w.Status != "Closed" && w.Status != "Cancelled")
                .OrderBy(w => w.DueOn)
                .ToList()
                .Select(w => new
                {
                    w.WorkOrderId,
                    w.Reference,
                    w.Title,
                    Vehicle = w.Vehicle.FleetNumber,
                    w.Priority,
                    w.Status,
                    DueOn = Formats.Short(w.DueOn),
                    IsOverdue = w.DueOn.HasValue && w.DueOn.Value < DateTime.Today
                });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult RecentActivity(int take = 15)
        {
            var rows = db.AuditEntries
                .OrderByDescending(a => a.OccurredOn)
                .Take(take)
                .ToList()
                .Select(a => new { a.EntityName, a.EntityId, a.Action, a.UserName, OccurredOn = Formats.Long(a.OccurredOn), a.Detail });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>Rendered into the layout on every page.</summary>
        [ChildActionOnly]
        public PartialViewResult NavSummary()
        {
            var today = DateTime.Today;
            ViewBag.OpenCount = db.WorkOrders.Count(w => w.Status != "Closed" && w.Status != "Cancelled");
            ViewBag.OverdueCount = db.WorkOrders.Count(w => w.Status != "Closed" && w.Status != "Cancelled" && w.DueOn < today);
            ViewBag.CanManage = Access.CanManage();
            return PartialView("_NavSummary");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
