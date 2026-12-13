using System;
using System.Linq;
using System.Web.Mvc;
using Marlowe.Fleet.Web.Data;
using Marlowe.Fleet.Web.Helpers;

namespace Marlowe.Fleet.Web.Controllers
{
    public class TechniciansController : Controller
    {
        private readonly FleetEntities db = new FleetEntities();

        public ActionResult Index()
        {
            if (!Access.CanManage())
            {
                return new HttpStatusCodeResult(403, "Supervisors only.");
            }

            ViewBag.Depots = db.Depots.Where(d => d.IsActive).OrderBy(d => d.Name).ToList();
            return View();
        }

        public JsonResult List(int? depotId)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Supervisors only." }, JsonRequestBehavior.AllowGet);
            }

            var query = db.Technicians.AsQueryable();
            if (depotId.HasValue)
            {
                query = query.Where(t => t.DepotId == depotId.Value);
            }

            var rows = query.OrderBy(t => t.FullName).ToList().Select(t => new
            {
                t.TechnicianId,
                t.UserName,
                t.FullName,
                t.Email,
                Depot = t.Depot.Name,
                t.DepotId,
                t.HourlyRate,
                t.IsActive,
                OpenWorkOrders = t.WorkOrders.Count(w => w.Status != "Closed" && w.Status != "Cancelled")
            });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Workload()
        {
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var rows = db.Technicians.Where(t => t.IsActive).ToList().Select(t => new
            {
                t.FullName,
                Open = t.WorkOrders.Count(w => w.Status == "Open" || w.Status == "InProgress" || w.Status == "OnHold"),
                ClosedThisMonth = t.WorkOrders.Count(w => w.ClosedOn >= monthStart),
                HoursThisMonth = t.WorkOrders.Where(w => w.ClosedOn >= monthStart).Sum(w => w.LabourHours)
            });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult Save(int technicianId, int depotId, string userName, string fullName, string email, decimal hourlyRate)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Supervisors only." });
            }

            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(fullName) || hourlyRate <= 0)
            {
                return Json(new { success = false, message = "User name, full name and hourly rate are required." });
            }

            userName = userName.Trim().ToLower();
            if (db.Technicians.Any(t => t.UserName == userName && t.TechnicianId != technicianId))
            {
                return Json(new { success = false, message = "That user name is already a technician." });
            }

            var technician = technicianId == 0 ? db.Technicians.Add(new Technician { IsActive = true }) : db.Technicians.Find(technicianId);
            if (technician == null)
            {
                return Json(new { success = false, message = "Technician not found." });
            }

            technician.DepotId = depotId;
            technician.UserName = userName;
            technician.FullName = fullName.Trim();
            technician.Email = (email ?? string.Empty).Trim();
            technician.HourlyRate = hourlyRate;
            db.SaveChanges();
            return Json(new { success = true, id = technician.TechnicianId });
        }

        [HttpPost]
        public JsonResult SetActive(int id, bool active)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Supervisors only." });
            }

            var technician = db.Technicians.Find(id);
            if (technician == null)
            {
                return Json(new { success = false, message = "Technician not found." });
            }

            if (!active && technician.WorkOrders.Any(w => w.Status == "Open" || w.Status == "InProgress" || w.Status == "OnHold"))
            {
                return Json(new { success = false, message = "Reassign this technician's open work orders first." });
            }

            technician.IsActive = active;
            Audit.Write(db, "Technician", id, active ? "Restored" : "Deactivated");
            db.SaveChanges();
            return Json(new { success = true });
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
