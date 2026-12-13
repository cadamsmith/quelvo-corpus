using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Elmah;
using Marlowe.Fleet.Web.Data;
using Marlowe.Fleet.Web.Helpers;
using Marlowe.Fleet.Web.Models;
using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Controllers
{
    public class WorkOrdersController : Controller
    {
        private static readonly string[] Priorities = { "Low", "Normal", "High", "Urgent" };
        private static readonly string[] OpenStatuses = { "Open", "InProgress", "OnHold" };

        private readonly FleetEntities db = new FleetEntities();

        public ActionResult Index()
        {
            ViewBag.CanEdit = Access.CanEdit();
            ViewBag.CanManage = Access.CanManage();
            ViewBag.Depots = db.Depots.Where(d => d.IsActive).OrderBy(d => d.Name).ToList();
            return View();
        }

        // ---------------------------------------------------------------- reading

        public JsonResult List(string status, int? depotId, int? technicianId, string priority, string search, bool overdueOnly = false, int start = 0, int length = 25, int draw = 0)
        {
            var today = DateTime.Today;
            IQueryable<WorkOrder> query = db.WorkOrders;

            if (!string.IsNullOrEmpty(status))
            {
                query = status == "AllOpen"
                    ? query.Where(w => OpenStatuses.Contains(w.Status))
                    : query.Where(w => w.Status == status);
            }

            if (depotId.HasValue)
            {
                query = query.Where(w => w.Vehicle.DepotId == depotId.Value);
            }

            if (technicianId.HasValue)
            {
                query = query.Where(w => w.TechnicianId == technicianId.Value);
            }

            if (!string.IsNullOrEmpty(priority))
            {
                query = query.Where(w => w.Priority == priority);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(w => w.Reference.Contains(search) || w.Title.Contains(search) || w.Vehicle.FleetNumber.Contains(search) || w.Vehicle.Registration.Contains(search));
            }

            if (overdueOnly)
            {
                query = query.Where(w => OpenStatuses.Contains(w.Status) && w.DueOn < today);
            }

            var total = db.WorkOrders.Count();
            var filtered = query.Count();
            var rows = query
                .OrderByDescending(w => w.OpenedOn)
                .Skip(start)
                .Take(length)
                .ToList()
                .Select(w => new
                {
                    w.WorkOrderId,
                    w.Reference,
                    w.Title,
                    Vehicle = w.Vehicle.FleetNumber,
                    Depot = w.Vehicle.Depot.Code,
                    Technician = w.Technician != null ? w.Technician.FullName : string.Empty,
                    w.Priority,
                    w.Status,
                    OpenedOn = Formats.Short(w.OpenedOn),
                    DueOn = Formats.Short(w.DueOn),
                    IsOverdue = OpenStatuses.Contains(w.Status) && w.DueOn.HasValue && w.DueOn.Value < today,
                    TotalCost = Formats.Money(w.TotalCost)
                });

            return Json(new { draw, recordsTotal = total, recordsFiltered = filtered, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Get(int id)
        {
            var order = db.WorkOrders.Find(id);
            if (order == null)
            {
                return Json(new { success = false, message = "Work order not found." }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                success = true,
                data = new
                {
                    order.WorkOrderId,
                    order.Reference,
                    order.VehicleId,
                    Vehicle = order.Vehicle.FleetNumber + " (" + order.Vehicle.Registration + ")",
                    order.TechnicianId,
                    order.Title,
                    order.Description,
                    order.Priority,
                    order.Status,
                    // Left as a DateTime on purpose: the dialog script parses the /Date(...)/ form.
                    order.OpenedOn,
                    order.OpenedBy,
                    DueOn = Formats.Short(order.DueOn),
                    ClosedOn = Formats.Long(order.ClosedOn),
                    order.ClosedBy,
                    order.OdometerKm,
                    order.LabourHours,
                    order.TotalCost,
                    CanEdit = Access.CanEdit() && order.Status != "Closed",
                    CanClose = Access.CanManage() && order.Status != "Closed"
                }
            }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Lines(int id)
        {
            var rows = db.WorkOrderLines
                .Where(l => l.WorkOrderId == id)
                .OrderBy(l => l.AddedOn)
                .ToList()
                .Select(l => new
                {
                    l.WorkOrderLineId,
                    l.PartId,
                    l.Part.PartNumber,
                    l.Part.Description,
                    l.Quantity,
                    UnitCost = Formats.Money(l.UnitCost),
                    LineCost = Formats.Money(l.Quantity * l.UnitCost),
                    AddedOn = Formats.Long(l.AddedOn),
                    l.AddedBy
                });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult History(int id)
        {
            var rows = db.AuditEntries
                .Where(a => a.EntityName == "WorkOrder" && a.EntityId == id)
                .OrderByDescending(a => a.OccurredOn)
                .ToList()
                .Select(a => new { a.Action, a.UserName, OccurredOn = Formats.Long(a.OccurredOn), a.Detail });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Overdue(int? depotId)
        {
            var today = DateTime.Today;
            var query = db.WorkOrders.Where(w => OpenStatuses.Contains(w.Status) && w.DueOn < today);
            if (depotId.HasValue)
            {
                query = query.Where(w => w.Vehicle.DepotId == depotId.Value);
            }

            var rows = query.OrderBy(w => w.DueOn).ToList().Select(w => new
            {
                w.WorkOrderId,
                w.Reference,
                w.Title,
                Vehicle = w.Vehicle.FleetNumber,
                Technician = w.Technician != null ? w.Technician.FullName : "Unassigned",
                DueOn = Formats.Short(w.DueOn),
                DaysOverdue = (today - w.DueOn.Value).Days
            });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult ByVehicle(int vehicleId)
        {
            var rows = db.WorkOrders
                .Where(w => w.VehicleId == vehicleId)
                .OrderByDescending(w => w.OpenedOn)
                .ToList()
                .Select(w => new { w.WorkOrderId, w.Reference, w.Title, w.Status, OpenedOn = Formats.Short(w.OpenedOn), ClosedOn = Formats.Short(w.ClosedOn), TotalCost = Formats.Money(w.TotalCost) });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult ByTechnician(int technicianId, bool openOnly = true)
        {
            var query = db.WorkOrders.Where(w => w.TechnicianId == technicianId);
            if (openOnly)
            {
                query = query.Where(w => OpenStatuses.Contains(w.Status));
            }

            var rows = query.OrderBy(w => w.DueOn).ToList().Select(w => new { w.WorkOrderId, w.Reference, w.Title, w.Priority, w.Status, DueOn = Formats.Short(w.DueOn), w.LabourHours });
            return Json(new { success = true, data = rows }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult Stats(int? depotId)
        {
            var query = db.WorkOrders.AsQueryable();
            if (depotId.HasValue)
            {
                query = query.Where(w => w.Vehicle.DepotId == depotId.Value);
            }

            var byStatus = query.GroupBy(w => w.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToList();
            var byPriority = query.Where(w => OpenStatuses.Contains(w.Status)).GroupBy(w => w.Priority).Select(g => new { Priority = g.Key, Count = g.Count() }).ToList();
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var closedThisMonth = query.Where(w => w.ClosedOn >= monthStart);

            return Json(new
            {
                success = true,
                byStatus,
                byPriority,
                closedThisMonth = closedThisMonth.Count(),
                costThisMonth = closedThisMonth.Sum(w => (decimal?)w.TotalCost) ?? 0m
            }, JsonRequestBehavior.AllowGet);
        }

        public JsonResult VehicleOptions(int? depotId)
        {
            var query = db.Vehicles.Where(v => v.Status != "Retired");
            if (depotId.HasValue)
            {
                query = query.Where(v => v.DepotId == depotId.Value);
            }

            var rows = query.OrderBy(v => v.FleetNumber).ToList().Select(v => new { id = v.VehicleId, text = v.FleetNumber + " - " + v.Make + " " + v.Model });
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public JsonResult TechnicianOptions(int? depotId)
        {
            var query = db.Technicians.Where(t => t.IsActive);
            if (depotId.HasValue)
            {
                query = query.Where(t => t.DepotId == depotId.Value);
            }

            var rows = query.OrderBy(t => t.FullName).Select(t => new { id = t.TechnicianId, text = t.FullName }).ToList();
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public JsonResult PartOptions(string term)
        {
            var query = db.Parts.Where(p => p.IsActive);
            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p => p.PartNumber.Contains(term) || p.Description.Contains(term));
            }

            var rows = query.OrderBy(p => p.PartNumber).Take(30).ToList().Select(p => new { id = p.PartId, text = p.PartNumber + " - " + p.Description, p.UnitCost, p.QuantityOnHand });
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public JsonResult PriorityOptions()
        {
            return Json(Priorities, JsonRequestBehavior.AllowGet);
        }

        // ---------------------------------------------------------------- writing

        [HttpPost]
        public JsonResult Create(WorkOrderInput input)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to create work orders." });
            }

            var problem = Validate(input);
            if (problem != null)
            {
                return Json(new { success = false, message = problem });
            }

            var vehicle = db.Vehicles.Find(input.VehicleId);
            if (vehicle == null || vehicle.Status == "Retired")
            {
                return Json(new { success = false, message = "That vehicle is not available." });
            }

            try
            {
                var order = new WorkOrder
                {
                    VehicleId = input.VehicleId,
                    TechnicianId = Access.CanManage() ? input.TechnicianId : null,
                    Reference = NextReference(),
                    Title = input.Title.Trim(),
                    Description = input.Description,
                    Priority = input.Priority,
                    Status = "Open",
                    OpenedOn = DateTime.Now,
                    OpenedBy = PlatformUser.UserName,
                    DueOn = Formats.ParseDate(input.DueOn),
                    OdometerKm = input.OdometerKm,
                    LabourHours = 0m,
                    TotalCost = 0m
                };
                db.WorkOrders.Add(order);
                db.SaveChanges();

                Audit.Write(db, "WorkOrder", order.WorkOrderId, "Created", order.Title);
                if (input.OdometerKm.HasValue && input.OdometerKm.Value > vehicle.OdometerKm)
                {
                    vehicle.OdometerKm = input.OdometerKm.Value;
                }

                db.SaveChanges();
                return Json(new { success = true, id = order.WorkOrderId, reference = order.Reference });
            }
            catch (Exception ex)
            {
                ErrorSignal.FromCurrentContext().Raise(ex);
                return Json(new { success = false, message = "The work order could not be saved." });
            }
        }

        [HttpPost]
        public JsonResult Update(WorkOrderInput input)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to change work orders." });
            }

            var order = db.WorkOrders.Find(input.WorkOrderId);
            if (order == null)
            {
                return Json(new { success = false, message = "Work order not found." });
            }

            if (order.Status == "Closed")
            {
                return Json(new { success = false, message = "A closed work order cannot be changed. Reopen it first." });
            }

            var problem = Validate(input);
            if (problem != null)
            {
                return Json(new { success = false, message = problem });
            }

            var changes = new List<string>();
            if (order.Title != input.Title.Trim())
            {
                changes.Add("title");
                order.Title = input.Title.Trim();
            }

            if (order.Priority != input.Priority)
            {
                changes.Add("priority " + order.Priority + " to " + input.Priority);
                order.Priority = input.Priority;
            }

            var due = Formats.ParseDate(input.DueOn);
            if (order.DueOn != due)
            {
                changes.Add("due date");
                order.DueOn = due;
            }

            order.Description = input.Description;
            order.OdometerKm = input.OdometerKm;
            if (order.LabourHours != input.LabourHours)
            {
                changes.Add("labour hours " + order.LabourHours + " to " + input.LabourHours);
                order.LabourHours = input.LabourHours;
            }

            // Only supervisors and managers may move a work order to another vehicle.
            if (order.VehicleId != input.VehicleId)
            {
                if (!Access.CanManage())
                {
                    return Json(new { success = false, message = "Only a supervisor can move a work order to another vehicle." });
                }

                changes.Add("vehicle");
                order.VehicleId = input.VehicleId;
            }

            Audit.Write(db, "WorkOrder", order.WorkOrderId, "Updated", string.Join(", ", changes));
            db.SaveChanges();
            db.usp_RecalculateWorkOrderCost(order.WorkOrderId);

            return Json(new { success = true });
        }

        [HttpPost]
        public JsonResult Assign(int id, int? technicianId)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can assign work orders." });
            }

            var order = db.WorkOrders.Find(id);
            if (order == null || order.Status == "Closed")
            {
                return Json(new { success = false, message = "That work order cannot be assigned." });
            }

            string name = "nobody";
            if (technicianId.HasValue)
            {
                var technician = db.Technicians.Find(technicianId.Value);
                if (technician == null || !technician.IsActive)
                {
                    return Json(new { success = false, message = "That technician is not active." });
                }

                name = technician.FullName;
            }

            order.TechnicianId = technicianId;
            Audit.Write(db, "WorkOrder", id, "Assigned", "Assigned to " + name);
            db.SaveChanges();
            db.usp_RecalculateWorkOrderCost(id);
            return Json(new { success = true, technician = name });
        }

        [HttpPost]
        public JsonResult BulkAssign(int[] ids, int technicianId)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can assign work orders." });
            }

            if (ids == null || ids.Length == 0)
            {
                return Json(new { success = false, message = "Select at least one work order." });
            }

            var technician = db.Technicians.Find(technicianId);
            if (technician == null || !technician.IsActive)
            {
                return Json(new { success = false, message = "That technician is not active." });
            }

            var changed = 0;
            foreach (var id in ids)
            {
                var order = db.WorkOrders.Find(id);
                if (order == null || order.Status == "Closed")
                {
                    continue;
                }

                order.TechnicianId = technicianId;
                Audit.Write(db, "WorkOrder", id, "Assigned", "Assigned to " + technician.FullName + " (bulk)");
                db.SaveChanges();
                changed++;
            }

            return Json(new { success = true, changed });
        }

        [HttpPost]
        public JsonResult Start(int id)
        {
            return ChangeStatus(id, "InProgress", new[] { "Open", "OnHold" }, false);
        }

        [HttpPost]
        public JsonResult Hold(int id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return Json(new { success = false, message = "Give a reason for putting the work on hold." });
            }

            return ChangeStatus(id, "OnHold", new[] { "Open", "InProgress" }, false, reason);
        }

        [HttpPost]
        public JsonResult Cancel(int id, string reason)
        {
            return ChangeStatus(id, "Cancelled", OpenStatuses, true, reason);
        }

        [HttpPost]
        public JsonResult Close(int id, decimal labourHours, int? odometerKm)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can close work orders." });
            }

            var order = db.WorkOrders.Find(id);
            if (order == null)
            {
                return Json(new { success = false, message = "Work order not found." });
            }

            if (order.Status == "Closed" || order.Status == "Cancelled")
            {
                return Json(new { success = false, message = "That work order is already " + order.Status.ToLower() + "." });
            }

            if (order.TechnicianId == null)
            {
                return Json(new { success = false, message = "Assign a technician before closing." });
            }

            order.LabourHours = labourHours;
            order.Status = "Closed";
            order.ClosedOn = DateTime.Now;
            order.ClosedBy = PlatformUser.UserName;
            if (odometerKm.HasValue)
            {
                order.OdometerKm = odometerKm;
                if (odometerKm.Value > order.Vehicle.OdometerKm)
                {
                    order.Vehicle.OdometerKm = odometerKm.Value;
                }
            }

            // A vehicle goes back into service when its last open work order closes.
            var otherOpen = db.WorkOrders.Any(w => w.VehicleId == order.VehicleId && w.WorkOrderId != id && OpenStatuses.Contains(w.Status));
            if (!otherOpen && order.Vehicle.Status == "OffRoad")
            {
                order.Vehicle.Status = "InService";
                Audit.Write(db, "Vehicle", order.VehicleId, "Returned", "Back in service after " + order.Reference);
            }

            Audit.Write(db, "WorkOrder", id, "Closed", "Closed with " + labourHours + " labour hours");
            db.SaveChanges();
            db.usp_RecalculateWorkOrderCost(id);

            db.Entry(order).Reload();
            return Json(new { success = true, totalCost = Formats.Money(order.TotalCost) });
        }

        [HttpPost]
        public JsonResult BulkClose(int[] ids)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can close work orders." });
            }

            var closed = 0;
            var skipped = new List<string>();
            foreach (var id in ids ?? new int[0])
            {
                var order = db.WorkOrders.Find(id);
                if (order == null)
                {
                    continue;
                }

                if (!OpenStatuses.Contains(order.Status) || order.TechnicianId == null)
                {
                    skipped.Add(order.Reference);
                    continue;
                }

                order.Status = "Closed";
                order.ClosedOn = DateTime.Now;
                order.ClosedBy = PlatformUser.UserName;
                Audit.Write(db, "WorkOrder", id, "Closed", "Closed in bulk");
                db.SaveChanges();
                db.usp_RecalculateWorkOrderCost(id);
                closed++;
            }

            return Json(new { success = true, closed, skipped });
        }

        [HttpPost]
        public JsonResult Reopen(int id, string reason)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can reopen work orders." });
            }

            var order = db.WorkOrders.Find(id);
            if (order == null || order.Status != "Closed")
            {
                return Json(new { success = false, message = "Only a closed work order can be reopened." });
            }

            order.Status = "InProgress";
            order.ClosedOn = null;
            order.ClosedBy = null;
            Audit.Write(db, "WorkOrder", id, "Reopened", reason);
            db.SaveChanges();
            return Json(new { success = true });
        }

        [HttpPost]
        public JsonResult Delete(int id)
        {
            if (!PlatformUser.IsInRole(Access.ManagerRole))
            {
                return Json(new { success = false, message = "Only a manager can delete work orders." });
            }

            var order = db.WorkOrders.Include(w => w.Lines).FirstOrDefault(w => w.WorkOrderId == id);
            if (order == null)
            {
                return Json(new { success = false, message = "Work order not found." });
            }

            // Put the parts back on the shelf before the lines go.
            foreach (var line in order.Lines.ToList())
            {
                line.Part.QuantityOnHand += line.Quantity;
                db.WorkOrderLines.Remove(line);
            }

            db.SaveChanges();
            db.WorkOrders.Remove(order);
            Audit.Write(db, "WorkOrder", id, "Deleted", order.Reference + " " + order.Title);
            db.SaveChanges();
            return Json(new { success = true });
        }

        // ---------------------------------------------------------------- parts on a work order

        [HttpPost]
        public JsonResult AddLine(int workOrderId, int partId, int quantity)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to add parts." });
            }

            if (quantity < 1)
            {
                return Json(new { success = false, message = "Quantity must be at least 1." });
            }

            var order = db.WorkOrders.Find(workOrderId);
            var part = db.Parts.Find(partId);
            if (order == null || part == null || !part.IsActive)
            {
                return Json(new { success = false, message = "Work order or part not found." });
            }

            if (order.Status == "Closed" || order.Status == "Cancelled")
            {
                return Json(new { success = false, message = "Parts cannot be added to a " + order.Status.ToLower() + " work order." });
            }

            if (part.QuantityOnHand < quantity)
            {
                return Json(new { success = false, message = "Only " + part.QuantityOnHand + " in stock." });
            }

            // Stock is taken first and saved, then the line is added and saved. There is no transaction.
            part.QuantityOnHand -= quantity;
            db.SaveChanges();

            db.WorkOrderLines.Add(new WorkOrderLine
            {
                WorkOrderId = workOrderId,
                PartId = partId,
                Quantity = quantity,
                UnitCost = part.UnitCost,
                AddedOn = DateTime.Now,
                AddedBy = PlatformUser.UserName
            });
            Audit.Write(db, "WorkOrder", workOrderId, "PartAdded", quantity + " x " + part.PartNumber);
            db.SaveChanges();
            db.usp_RecalculateWorkOrderCost(workOrderId);

            return Json(new { success = true, belowReorder = part.QuantityOnHand < part.ReorderLevel, remaining = part.QuantityOnHand });
        }

        [HttpPost]
        public JsonResult UpdateLine(int lineId, int quantity)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to change parts." });
            }

            var line = db.WorkOrderLines.Find(lineId);
            if (line == null || quantity < 1)
            {
                return Json(new { success = false, message = "Line not found, or quantity below 1." });
            }

            var difference = quantity - line.Quantity;
            if (difference > line.Part.QuantityOnHand)
            {
                return Json(new { success = false, message = "Only " + line.Part.QuantityOnHand + " more in stock." });
            }

            line.Part.QuantityOnHand -= difference;
            line.Quantity = quantity;
            db.SaveChanges();
            db.usp_RecalculateWorkOrderCost(line.WorkOrderId);
            return Json(new { success = true });
        }

        [HttpPost]
        public JsonResult RemoveLine(int lineId)
        {
            if (!Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to remove parts." });
            }

            var line = db.WorkOrderLines.Find(lineId);
            if (line == null)
            {
                return Json(new { success = false, message = "Line not found." });
            }

            var workOrderId = line.WorkOrderId;
            line.Part.QuantityOnHand += line.Quantity;
            Audit.Write(db, "WorkOrder", workOrderId, "PartRemoved", line.Quantity + " x " + line.Part.PartNumber);
            db.WorkOrderLines.Remove(line);
            db.SaveChanges();
            db.usp_RecalculateWorkOrderCost(workOrderId);
            return Json(new { success = true });
        }

        // ---------------------------------------------------------------- helpers

        private JsonResult ChangeStatus(int id, string newStatus, string[] allowedFrom, bool needsManage, string note = null)
        {
            if (needsManage ? !Access.CanManage() : !Access.CanEdit())
            {
                return Json(new { success = false, message = "You are not permitted to do that." });
            }

            var order = db.WorkOrders.Find(id);
            if (order == null)
            {
                return Json(new { success = false, message = "Work order not found." });
            }

            if (!allowedFrom.Contains(order.Status))
            {
                return Json(new { success = false, message = "A work order that is " + order.Status + " cannot become " + newStatus + "." });
            }

            // Technicians may only move their own work.
            if (!Access.CanManage() && (order.Technician == null || order.Technician.UserName != PlatformUser.UserName))
            {
                return Json(new { success = false, message = "That work order is not assigned to you." });
            }

            var old = order.Status;
            order.Status = newStatus;
            if (newStatus == "InProgress" && order.Vehicle.Status == "InService" && order.Priority == "Urgent")
            {
                order.Vehicle.Status = "OffRoad";
            }

            Audit.Write(db, "WorkOrder", id, "Status", old + " to " + newStatus + (string.IsNullOrEmpty(note) ? string.Empty : ": " + note));
            db.SaveChanges();
            return Json(new { success = true, status = newStatus });
        }

        private static string Validate(WorkOrderInput input)
        {
            if (input == null)
            {
                return "Nothing was sent.";
            }

            if (string.IsNullOrWhiteSpace(input.Title))
            {
                return "A title is required.";
            }

            if (input.Title.Length > 120)
            {
                return "The title is too long (120 characters at most).";
            }

            if (!Priorities.Contains(input.Priority))
            {
                return "Choose a priority.";
            }

            if (!string.IsNullOrEmpty(input.DueOn) && Formats.ParseDate(input.DueOn) == null)
            {
                return "The due date must be in the form dd/mm/yyyy.";
            }

            if (input.LabourHours < 0 || input.LabourHours > 999)
            {
                return "Labour hours must be between 0 and 999.";
            }

            return null;
        }

        private string NextReference()
        {
            var year = DateTime.Today.Year;
            var prefix = "WO-" + year + "-";
            var count = db.WorkOrders.Count(w => w.Reference.StartsWith(prefix));
            return prefix + (count + 1).ToString("0000");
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
