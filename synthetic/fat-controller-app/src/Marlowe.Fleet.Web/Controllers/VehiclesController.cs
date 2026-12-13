using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using Elmah;
using Marlowe.Fleet.Web.Data;
using Marlowe.Fleet.Web.Helpers;
using Marlowe.Fleet.Web.Models;
using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Controllers
{
    public class VehiclesController : Controller
    {
        private static readonly string[] VehicleTypes = { "Van", "RefuseTruck", "Sweeper", "Tipper", "Car", "Trailer" };
        private static readonly string[] InspectionTypes = { "Roadworthy", "Emissions", "LiftGear", "Tachograph" };

        private readonly FleetEntities db = new FleetEntities();

        public ActionResult Index()
        {
            ViewBag.CanEdit = Access.CanEdit();
            ViewBag.CanManage = Access.CanManage();
            ViewBag.Depots = db.Depots.Where(d => d.IsActive).OrderBy(d => d.Name).ToList();
            ViewBag.VehicleTypes = VehicleTypes;
            return View();
        }

        public ActionResult Details(int id)
        {
            var vehicle = db.Vehicles.Find(id);
            if (vehicle == null)
            {
                return HttpNotFound();
            }

            ViewBag.CanEdit = Access.CanEdit();
            ViewBag.CanManage = Access.CanManage();
            ViewBag.InspectionTypes = InspectionTypes;
            // Remembered so the work order page can offer "back to vehicle".
            Session["LastVehicleId"] = id;
            return View(vehicle);
        }

        // ---------------------------------------------------------------- reading

        public JsonResult List(int? depotId, string status, string vehicleType, string search, bool includeRetired = false)
        {
            IQueryable<Vehicle> query = db.Vehicles;
            if (!includeRetired)
            {
                query = query.Where(v => v.Status != "Retired");
            }

            if (depotId.HasValue)
            {
                query = query.Where(v => v.DepotId == depotId.Value);
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(v => v.Status == status);
            }

            if (!string.IsNullOrEmpty(vehicleType))
            {
                query = query.Where(v => v.VehicleType == vehicleType);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(v => v.FleetNumber.Contains(search) || v.Registration.Contains(search) || v.Make.Contains(search) || v.Model.Contains(search));
            }

            var today = DateTime.Today;
            var rows = query.OrderBy(v => v.FleetNumber).ToList().Select(v => new
            {
                v.VehicleId,
                v.FleetNumber,
                v.Registration,
                Description = v.Make + " " + v.Model,
                v.VehicleType,
                Depot = v.Depot.Name,
                v.OdometerKm,
                v.Status,
                OpenWorkOrders = v.WorkOrders.Count(w => w.Status != "Closed" && w.Status != "Cancelled"),
                NextInspection = Formats.Short(v.Inspections.Where(i => i.CompletedOn == null).OrderBy(i => i.DueOn).Select(i => (DateTime?)i.DueOn).FirstOrDefault()),
                InspectionOverdue = v.Inspections.Any(i => i.CompletedOn == null && i.DueOn < today)
            });

            return Json(new { data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Get(int id)
        {
            var v = db.Vehicles.Find(id);
            if (v == null)
            {
                return Json(new { success = false, message = "Vehicle not found." }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                success = true,
                data = new
                {
                    v.VehicleId,
                    v.DepotId,
                    v.FleetNumber,
                    v.Registration,
                    v.Make,
                    v.Model,
                    v.VehicleType,
                    v.YearBuilt,
                    v.OdometerKm,
                    v.Status,
                    AcquiredOn = Formats.Short(v.AcquiredOn),
                    RetiredOn = Formats.Short(v.RetiredOn),
                    v.Notes
                }
            }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Search(string term)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            {
                return Json(new object[0], JsonRequestBehavior.AllowGet);
            }

            var rows = db.Vehicles
                .Where(v => v.FleetNumber.Contains(term) || v.Registration.Contains(term))
                .OrderBy(v => v.FleetNumber)
                .Take(10)
                .ToList()
                .Select(v => new { id = v.VehicleId, label = v.FleetNumber + " " + v.Registration, v.Status });
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public JsonResult StatusSummary()
        {
            var rows = db.Vehicles
                .GroupBy(v => new { v.Depot.Name, v.Status })
                .Select(g => new { Depot = g.Key.Name, g.Key.Status, Count = g.Count() })
                .OrderBy(r => r.Depot)
                .ThenBy(r => r.Status)
                .ToList();
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult MakeModelOptions()
        {
            var rows = db.Vehicles.Select(v => new { v.Make, v.Model }).Distinct().OrderBy(m => m.Make).ThenBy(m => m.Model).ToList();
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public JsonResult CostSummary(int id)
        {
            var orders = db.WorkOrders.Where(w => w.VehicleId == id && w.Status == "Closed").ToList();
            var byYear = orders
                .GroupBy(w => w.ClosedOn.Value.Year)
                .OrderBy(g => g.Key)
                .Select(g => new { Year = g.Key, WorkOrders = g.Count(), Labour = g.Sum(w => w.LabourHours), Cost = Formats.Money(g.Sum(w => w.TotalCost)) });
            return Json(new { success = true, total = Formats.Money(orders.Sum(w => w.TotalCost)), byYear }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Inspections(int id)
        {
            var today = DateTime.Today;
            var rows = db.Inspections
                .Where(i => i.VehicleId == id)
                .OrderByDescending(i => i.DueOn)
                .ToList()
                .Select(i => new
                {
                    i.InspectionId,
                    i.InspectionType,
                    DueOn = Formats.Short(i.DueOn),
                    CompletedOn = Formats.Short(i.CompletedOn),
                    i.Result,
                    i.InspectorName,
                    i.Notes,
                    IsOverdue = i.CompletedOn == null && i.DueOn < today
                });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult OverdueInspections(int? depotId)
        {
            // The list comes from a stored procedure; the dates stay as DateTime values in the JSON.
            var rows = db.usp_OverdueInspections(depotId, DateTime.Today).ToList();
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        // ---------------------------------------------------------------- writing

        [HttpPost]
        public JsonResult Create(VehicleInput input)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can add vehicles." });
            }

            var problem = Validate(input, 0);
            if (problem != null)
            {
                return Json(new { success = false, message = problem });
            }

            try
            {
                var vehicle = new Vehicle
                {
                    DepotId = input.DepotId,
                    FleetNumber = input.FleetNumber.Trim().ToUpper(),
                    Registration = input.Registration.Trim().ToUpper(),
                    Make = input.Make.Trim(),
                    Model = input.Model.Trim(),
                    VehicleType = input.VehicleType,
                    YearBuilt = input.YearBuilt,
                    OdometerKm = input.OdometerKm,
                    Status = "InService",
                    AcquiredOn = Formats.ParseDate(input.AcquiredOn) ?? DateTime.Today,
                    Notes = input.Notes
                };
                db.Vehicles.Add(vehicle);
                db.SaveChanges();

                // Every new vehicle gets its first roadworthiness inspection a year out.
                db.Inspections.Add(new Inspection { VehicleId = vehicle.VehicleId, InspectionType = "Roadworthy", DueOn = vehicle.AcquiredOn.AddYears(1) });
                Audit.Write(db, "Vehicle", vehicle.VehicleId, "Created", vehicle.FleetNumber);
                db.SaveChanges();
                return Json(new { success = true, id = vehicle.VehicleId });
            }
            catch (Exception ex)
            {
                ErrorSignal.FromCurrentContext().Raise(ex);
                return Json(new { success = false, message = "The vehicle could not be saved." });
            }
        }

        [HttpPost]
        public JsonResult Update(VehicleInput input)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to change vehicles." });
            }

            var vehicle = db.Vehicles.Find(input.VehicleId);
            if (vehicle == null)
            {
                return Json(new { success = false, message = "Vehicle not found." });
            }

            if (vehicle.Status == "Retired")
            {
                return Json(new { success = false, message = "A retired vehicle cannot be changed." });
            }

            var problem = Validate(input, input.VehicleId);
            if (problem != null)
            {
                return Json(new { success = false, message = problem });
            }

            if (input.OdometerKm < vehicle.OdometerKm && !Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can lower an odometer reading." });
            }

            vehicle.FleetNumber = input.FleetNumber.Trim().ToUpper();
            vehicle.Registration = input.Registration.Trim().ToUpper();
            vehicle.Make = input.Make.Trim();
            vehicle.Model = input.Model.Trim();
            vehicle.VehicleType = input.VehicleType;
            vehicle.YearBuilt = input.YearBuilt;
            vehicle.OdometerKm = input.OdometerKm;
            vehicle.Notes = input.Notes;
            Audit.Write(db, "Vehicle", vehicle.VehicleId, "Updated");
            db.SaveChanges();
            return Json(new { success = true });
        }

        [HttpPost]
        public JsonResult UpdateOdometer(int id, int odometerKm)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to change vehicles." });
            }

            var vehicle = db.Vehicles.Find(id);
            if (vehicle == null)
            {
                return Json(new { success = false, message = "Vehicle not found." });
            }

            if (odometerKm < vehicle.OdometerKm)
            {
                return Json(new { success = false, message = "The reading is lower than the last one (" + vehicle.OdometerKm + " km)." });
            }

            var old = vehicle.OdometerKm;
            vehicle.OdometerKm = odometerKm;
            Audit.Write(db, "Vehicle", id, "Odometer", old + " to " + odometerKm);
            db.SaveChanges();
            return Json(new { success = true });
        }

        [HttpPost]
        public JsonResult SetOffRoad(int id, bool offRoad, string reason)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to change vehicles." });
            }

            var vehicle = db.Vehicles.Find(id);
            if (vehicle == null || vehicle.Status == "Retired")
            {
                return Json(new { success = false, message = "Vehicle not found." });
            }

            vehicle.Status = offRoad ? "OffRoad" : "InService";
            Audit.Write(db, "Vehicle", id, offRoad ? "OffRoad" : "Returned", reason);
            db.SaveChanges();
            return Json(new { success = true, status = vehicle.Status });
        }

        [HttpPost]
        public JsonResult Transfer(int id, int depotId)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can transfer vehicles." });
            }

            var vehicle = db.Vehicles.Find(id);
            var depot = db.Depots.Find(depotId);
            if (vehicle == null || depot == null || !depot.IsActive)
            {
                return Json(new { success = false, message = "Vehicle or depot not found." });
            }

            if (vehicle.DepotId == depotId)
            {
                return Json(new { success = false, message = "The vehicle is already at " + depot.Name + "." });
            }

            var from = vehicle.Depot.Name;
            vehicle.DepotId = depotId;

            // Open work orders lose their technician: technicians belong to a depot.
            var open = db.WorkOrders.Where(w => w.VehicleId == id && w.Status != "Closed" && w.Status != "Cancelled").ToList();
            foreach (var order in open)
            {
                order.TechnicianId = null;
                Audit.Write(db, "WorkOrder", order.WorkOrderId, "Unassigned", "Vehicle transferred to " + depot.Name);
            }

            Audit.Write(db, "Vehicle", id, "Transferred", from + " to " + depot.Name);
            db.SaveChanges();
            return Json(new { success = true, unassigned = open.Count });
        }

        [HttpPost]
        public JsonResult Retire(int id, string retiredOn, string notes)
        {
            if (!PlatformUser.IsInRole(Access.ManagerRole))
            {
                return Json(new { success = false, message = "Only a manager can retire vehicles." });
            }

            var vehicle = db.Vehicles.Find(id);
            if (vehicle == null || vehicle.Status == "Retired")
            {
                return Json(new { success = false, message = "Vehicle not found, or already retired." });
            }

            if (db.WorkOrders.Any(w => w.VehicleId == id && w.Status != "Closed" && w.Status != "Cancelled"))
            {
                return Json(new { success = false, message = "Close or cancel the open work orders first." });
            }

            vehicle.Status = "Retired";
            vehicle.RetiredOn = Formats.ParseDate(retiredOn) ?? DateTime.Today;
            if (!string.IsNullOrWhiteSpace(notes))
            {
                vehicle.Notes = (vehicle.Notes + Environment.NewLine + notes).Trim();
            }

            // Outstanding inspections no longer apply.
            foreach (var inspection in db.Inspections.Where(i => i.VehicleId == id && i.CompletedOn == null).ToList())
            {
                db.Inspections.Remove(inspection);
            }

            Audit.Write(db, "Vehicle", id, "Retired", notes);
            db.SaveChanges();
            return Json(new { success = true });
        }

        // ---------------------------------------------------------------- inspections

        [HttpPost]
        public JsonResult AddInspection(int vehicleId, string inspectionType, string dueOn)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to schedule inspections." });
            }

            var due = Formats.ParseDate(dueOn);
            if (!InspectionTypes.Contains(inspectionType) || due == null)
            {
                return Json(new { success = false, message = "Choose a type and a due date (dd/mm/yyyy)." });
            }

            if (db.Inspections.Any(i => i.VehicleId == vehicleId && i.InspectionType == inspectionType && i.CompletedOn == null))
            {
                return Json(new { success = false, message = "That inspection is already scheduled." });
            }

            var inspection = new Inspection { VehicleId = vehicleId, InspectionType = inspectionType, DueOn = due.Value };
            db.Inspections.Add(inspection);
            db.SaveChanges();
            return Json(new { success = true, id = inspection.InspectionId });
        }

        [HttpPost]
        public JsonResult CompleteInspection(int id, string completedOn, string result, string inspectorName, string notes, bool scheduleNext = true)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to record inspections." });
            }

            var inspection = db.Inspections.Find(id);
            if (inspection == null || inspection.CompletedOn != null)
            {
                return Json(new { success = false, message = "Inspection not found, or already recorded." });
            }

            if (result != "Pass" && result != "Fail" && result != "Advisory")
            {
                return Json(new { success = false, message = "Result must be Pass, Fail or Advisory." });
            }

            inspection.CompletedOn = Formats.ParseDate(completedOn) ?? DateTime.Today;
            inspection.Result = result;
            inspection.InspectorName = inspectorName;
            inspection.Notes = notes;

            int? workOrderId = null;
            if (result == "Fail")
            {
                // A failed inspection takes the vehicle off the road and raises an urgent work order.
                inspection.Vehicle.Status = "OffRoad";
                var prefix = "WO-" + DateTime.Today.Year + "-";
                var order = new WorkOrder
                {
                    VehicleId = inspection.VehicleId,
                    Reference = prefix + (db.WorkOrders.Count(w => w.Reference.StartsWith(prefix)) + 1).ToString("0000"),
                    Title = "Failed " + inspection.InspectionType + " inspection",
                    Description = notes,
                    Priority = "Urgent",
                    Status = "Open",
                    OpenedOn = DateTime.Now,
                    OpenedBy = PlatformUser.UserName,
                    DueOn = DateTime.Today.AddDays(7),
                    LabourHours = 0m,
                    TotalCost = 0m
                };
                db.WorkOrders.Add(order);
                db.SaveChanges();
                workOrderId = order.WorkOrderId;
                Audit.Write(db, "WorkOrder", order.WorkOrderId, "Created", "Raised by failed inspection");
            }
            else if (scheduleNext)
            {
                db.Inspections.Add(new Inspection { VehicleId = inspection.VehicleId, InspectionType = inspection.InspectionType, DueOn = inspection.CompletedOn.Value.AddYears(1) });
            }

            Audit.Write(db, "Vehicle", inspection.VehicleId, "Inspection", inspection.InspectionType + ": " + result);
            db.SaveChanges();
            return Json(new { success = true, workOrderId });
        }

        [HttpPost]
        public JsonResult DeleteInspection(int id)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can delete inspections." });
            }

            var inspection = db.Inspections.Find(id);
            if (inspection == null)
            {
                return Json(new { success = false, message = "Inspection not found." });
            }

            if (inspection.CompletedOn != null)
            {
                return Json(new { success = false, message = "A recorded inspection cannot be deleted." });
            }

            db.Inspections.Remove(inspection);
            db.SaveChanges();
            return Json(new { success = true });
        }

        // ---------------------------------------------------------------- helpers

        private string Validate(VehicleInput input, int existingId)
        {
            if (input == null)
            {
                return "Nothing was sent.";
            }

            var required = new Dictionary<string, string>
            {
                { "Fleet number", input.FleetNumber },
                { "Registration", input.Registration },
                { "Make", input.Make },
                { "Model", input.Model }
            };
            foreach (var pair in required)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    return pair.Key + " is required.";
                }
            }

            if (!VehicleTypes.Contains(input.VehicleType))
            {
                return "Choose a vehicle type.";
            }

            if (input.YearBuilt < 1980 || input.YearBuilt > DateTime.Today.Year + 1)
            {
                return "Year built is out of range.";
            }

            if (input.OdometerKm < 0)
            {
                return "The odometer reading cannot be negative.";
            }

            var fleetNumber = input.FleetNumber.Trim().ToUpper();
            if (db.Vehicles.Any(v => v.FleetNumber == fleetNumber && v.VehicleId != existingId))
            {
                return "Fleet number " + fleetNumber + " is already in use.";
            }

            if (existingId == 0 && !db.Depots.Any(d => d.DepotId == input.DepotId && d.IsActive))
            {
                return "Choose a depot.";
            }

            return null;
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
