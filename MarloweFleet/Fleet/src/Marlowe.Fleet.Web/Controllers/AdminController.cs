using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Marlowe.Fleet.Web.Data;
using Marlowe.Fleet.Web.Helpers;
using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Controllers
{
    /// <summary>The one controller that uses an authorization attribute; the role comes from the platform module.</summary>
    [Authorize(Roles = Access.ManagerRole)]
    public class AdminController : Controller
    {
        private readonly FleetEntities db = new FleetEntities();

        public ActionResult Index()
        {
            return View();
        }

        public JsonResult AuditLog(string entityName, string userName, string from, string to, int take = 200)
        {
            var query = db.AuditEntries.AsQueryable();
            if (!string.IsNullOrEmpty(entityName))
            {
                query = query.Where(a => a.EntityName == entityName);
            }

            if (!string.IsNullOrEmpty(userName))
            {
                query = query.Where(a => a.UserName == userName);
            }

            var fromDate = Formats.ParseDate(from);
            if (fromDate.HasValue)
            {
                query = query.Where(a => a.OccurredOn >= fromDate.Value);
            }

            var toDate = Formats.ParseDate(to);
            if (toDate.HasValue)
            {
                var end = toDate.Value.AddDays(1);
                query = query.Where(a => a.OccurredOn < end);
            }

            var rows = query.OrderByDescending(a => a.OccurredOn).Take(take).ToList()
                .Select(a => new { a.AuditEntryId, a.EntityName, a.EntityId, a.Action, a.UserName, OccurredOn = Formats.Long(a.OccurredOn), a.Detail });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Depots()
        {
            var rows = db.Depots.OrderBy(d => d.Name).ToList()
                .Select(d => new { d.DepotId, d.Code, d.Name, d.IsActive, Vehicles = d.Vehicles.Count(v => v.Status != "Retired"), Technicians = d.Technicians.Count(t => t.IsActive) });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult SaveDepot(int depotId, string code, string name, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, message = "Code and name are required." });
            }

            var depot = depotId == 0 ? db.Depots.Add(new Depot()) : db.Depots.Find(depotId);
            if (depot == null)
            {
                return Json(new { success = false, message = "Depot not found." });
            }

            if (!isActive && depot.Vehicles.Any(v => v.Status != "Retired"))
            {
                return Json(new { success = false, message = "Transfer the depot's vehicles before closing it." });
            }

            depot.Code = code.Trim().ToUpper();
            depot.Name = name.Trim();
            depot.IsActive = isActive;
            db.SaveChanges();
            Audit.Write(db, "Depot", depot.DepotId, depotId == 0 ? "Created" : "Updated", depot.Name);
            db.SaveChanges();
            return Json(new { success = true, id = depot.DepotId });
        }

        [HttpPost]
        public JsonResult PurgeAudit(int olderThanDays)
        {
            if (olderThanDays < 365)
            {
                return Json(new { success = false, message = "Audit entries are kept for at least a year." });
            }

            var cutoff = DateTime.Today.AddDays(-olderThanDays);
            var removed = db.Database.ExecuteSqlCommand("DELETE FROM dbo.AuditEntry WHERE OccurredOn < @p0", cutoff);
            Audit.Write(db, "AuditEntry", 0, "Purged", removed + " entries older than " + olderThanDays + " days");
            db.SaveChanges();
            return Json(new { success = true, removed });
        }

        public JsonResult WhoAmI()
        {
            var user = PlatformUser.Current;
            return Json(new
            {
                user.UserName,
                user.DisplayName,
                user.Department,
                user.Roles,
                Address = PlatformUser.ClientAddress,
                Machine = HttpContext.Server.MachineName,
                Session = Session.SessionID
            }, JsonRequestBehavior.AllowGet);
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
