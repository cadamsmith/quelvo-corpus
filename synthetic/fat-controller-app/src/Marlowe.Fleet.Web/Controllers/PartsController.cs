using System;
using System.Linq;
using System.Web.Mvc;
using Marlowe.Fleet.Web.Data;
using Marlowe.Fleet.Web.Helpers;
using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Controllers
{
    public class PartsController : Controller
    {
        private readonly FleetEntities db = new FleetEntities();

        public ActionResult Index()
        {
            ViewBag.CanAdjust = PlatformUser.HasAnyRole(Access.StoresRole, Access.ManagerRole);
            return View();
        }

        public JsonResult List(bool includeInactive = false)
        {
            // Entities are returned as they are, so proxies are switched off to keep the serializer out of the navigation properties.
            db.Configuration.ProxyCreationEnabled = false;
            var parts = db.Parts.Where(p => includeInactive || p.IsActive).OrderBy(p => p.PartNumber).ToList();
            return Json(new { data = parts }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult LowStock()
        {
            var rows = db.Parts
                .Where(p => p.IsActive && p.QuantityOnHand < p.ReorderLevel)
                .OrderBy(p => p.QuantityOnHand - p.ReorderLevel)
                .Select(p => new { p.PartId, p.PartNumber, p.Description, p.QuantityOnHand, p.ReorderLevel, Shortfall = p.ReorderLevel - p.QuantityOnHand })
                .ToList();
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Usage(int? year)
        {
            var rows = db.usp_PartUsageByMonth(year ?? DateTime.Today.Year).ToList();
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult WhereUsed(int id)
        {
            var rows = db.WorkOrderLines
                .Where(l => l.PartId == id)
                .OrderByDescending(l => l.AddedOn)
                .Take(50)
                .ToList()
                .Select(l => new { l.WorkOrder.Reference, Vehicle = l.WorkOrder.Vehicle.FleetNumber, l.Quantity, AddedOn = Formats.Short(l.AddedOn), l.AddedBy });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult Save(int partId, string partNumber, string description, decimal unitCost, int reorderLevel)
        {
            if (!PlatformUser.HasAnyRole(Access.StoresRole, Access.ManagerRole))
            {
                return Json(new { success = false, message = "Only stores staff can change parts." });
            }

            if (string.IsNullOrWhiteSpace(partNumber) || string.IsNullOrWhiteSpace(description) || unitCost < 0 || reorderLevel < 0)
            {
                return Json(new { success = false, message = "Part number, description, cost and reorder level are required." });
            }

            partNumber = partNumber.Trim().ToUpper();
            if (db.Parts.Any(p => p.PartNumber == partNumber && p.PartId != partId))
            {
                return Json(new { success = false, message = "Part number " + partNumber + " already exists." });
            }

            Part part;
            if (partId == 0)
            {
                part = new Part { QuantityOnHand = 0, IsActive = true };
                db.Parts.Add(part);
            }
            else
            {
                part = db.Parts.Find(partId);
                if (part == null)
                {
                    return Json(new { success = false, message = "Part not found." });
                }
            }

            part.PartNumber = partNumber;
            part.Description = description.Trim();
            part.UnitCost = unitCost;
            part.ReorderLevel = reorderLevel;
            db.SaveChanges();
            Audit.Write(db, "Part", part.PartId, partId == 0 ? "Created" : "Updated", partNumber);
            db.SaveChanges();
            return Json(new { success = true, id = part.PartId });
        }

        [HttpPost]
        public JsonResult AdjustStock(int id, int change, string reason)
        {
            if (!PlatformUser.HasAnyRole(Access.StoresRole, Access.ManagerRole))
            {
                return Json(new { success = false, message = "Only stores staff can adjust stock." });
            }

            var part = db.Parts.Find(id);
            if (part == null)
            {
                return Json(new { success = false, message = "Part not found." });
            }

            if (change == 0 || string.IsNullOrWhiteSpace(reason))
            {
                return Json(new { success = false, message = "Give a quantity and a reason." });
            }

            if (part.QuantityOnHand + change < 0)
            {
                return Json(new { success = false, message = "Stock cannot go below zero." });
            }

            part.QuantityOnHand += change;
            Audit.Write(db, "Part", id, "StockAdjusted", (change > 0 ? "+" : string.Empty) + change + ": " + reason);
            db.SaveChanges();
            return Json(new { success = true, quantityOnHand = part.QuantityOnHand, belowReorder = part.QuantityOnHand < part.ReorderLevel });
        }

        [HttpPost]
        public JsonResult SetActive(int id, bool active)
        {
            if (!PlatformUser.IsInRole(Access.ManagerRole))
            {
                return Json(new { success = false, message = "Only a manager can withdraw or restore parts." });
            }

            var part = db.Parts.Find(id);
            if (part == null)
            {
                return Json(new { success = false, message = "Part not found." });
            }

            part.IsActive = active;
            Audit.Write(db, "Part", id, active ? "Restored" : "Withdrawn");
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
