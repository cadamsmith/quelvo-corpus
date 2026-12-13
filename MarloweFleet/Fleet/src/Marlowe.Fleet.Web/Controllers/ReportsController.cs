using System;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Web.Mvc;
using Elmah;
using Marlowe.Fleet.Web.Data;
using Marlowe.Fleet.Web.Helpers;
using OfficeOpenXml;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Controllers
{
    public class ReportsController : Controller
    {
        private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly FleetEntities db = new FleetEntities();

        public ActionResult Index()
        {
            ViewBag.CanManage = Access.CanManage();
            ViewBag.Depots = db.Depots.Where(d => d.IsActive).OrderBy(d => d.Name).ToList();
            ViewBag.Years = Enumerable.Range(DateTime.Today.Year - 4, 5).Reverse().ToList();
            return View();
        }

        // ---------------------------------------------------------------- spreadsheets

        public ActionResult WorkOrdersExcel(string from, string to, int? depotId)
        {
            var fromDate = Formats.ParseDate(from) ?? DateTime.Today.AddMonths(-1);
            var toDate = (Formats.ParseDate(to) ?? DateTime.Today).AddDays(1);

            var query = db.WorkOrders.Where(w => w.OpenedOn >= fromDate && w.OpenedOn < toDate);
            if (depotId.HasValue)
            {
                query = query.Where(w => w.Vehicle.DepotId == depotId.Value);
            }

            var orders = query.OrderBy(w => w.OpenedOn).ToList();

            using (var package = new ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("Work orders");
                var headings = new[] { "Reference", "Vehicle", "Depot", "Title", "Priority", "Status", "Technician", "Opened", "Due", "Closed", "Labour hours", "Total cost" };
                for (var column = 0; column < headings.Length; column++)
                {
                    sheet.Cells[1, column + 1].Value = headings[column];
                }

                sheet.Cells[1, 1, 1, headings.Length].Style.Font.Bold = true;

                var row = 2;
                foreach (var order in orders)
                {
                    sheet.Cells[row, 1].Value = order.Reference;
                    sheet.Cells[row, 2].Value = order.Vehicle.FleetNumber;
                    sheet.Cells[row, 3].Value = order.Vehicle.Depot.Name;
                    sheet.Cells[row, 4].Value = order.Title;
                    sheet.Cells[row, 5].Value = order.Priority;
                    sheet.Cells[row, 6].Value = order.Status;
                    sheet.Cells[row, 7].Value = order.Technician != null ? order.Technician.FullName : string.Empty;
                    sheet.Cells[row, 8].Value = order.OpenedOn;
                    sheet.Cells[row, 9].Value = order.DueOn;
                    sheet.Cells[row, 10].Value = order.ClosedOn;
                    sheet.Cells[row, 11].Value = order.LabourHours;
                    sheet.Cells[row, 12].Value = order.TotalCost;
                    row++;
                }

                sheet.Cells[2, 8, Math.Max(row, 2), 10].Style.Numberformat.Format = "dd/mm/yyyy";
                sheet.Cells[2, 12, Math.Max(row, 2), 12].Style.Numberformat.Format = "#,##0.00";
                sheet.Cells[row, 11].Formula = "SUM(K2:K" + Math.Max(row - 1, 2) + ")";
                sheet.Cells[row, 12].Formula = "SUM(L2:L" + Math.Max(row - 1, 2) + ")";
                sheet.Cells[row, 11, row, 12].Style.Font.Bold = true;
                sheet.Cells[sheet.Dimension.Address].AutoFitColumns();

                var fileName = "work-orders-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".xlsx";
                return File(package.GetAsByteArray(), ExcelContentType, fileName);
            }
        }

        public ActionResult PartUsageExcel(int? year)
        {
            var reportYear = year ?? DateTime.Today.Year;
            var rows = db.usp_PartUsageByMonth(reportYear).ToList();

            using (var package = new ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("Usage " + reportYear);
                sheet.Cells[1, 1].Value = "Month";
                sheet.Cells[1, 2].Value = "Part number";
                sheet.Cells[1, 3].Value = "Description";
                sheet.Cells[1, 4].Value = "Quantity used";
                sheet.Cells[1, 5].Value = "Total cost";
                sheet.Cells[1, 1, 1, 5].Style.Font.Bold = true;

                var row = 2;
                foreach (var usage in rows)
                {
                    sheet.Cells[row, 1].Value = new DateTime(reportYear, usage.UsageMonth, 1).ToString("MMMM");
                    sheet.Cells[row, 2].Value = usage.PartNumber;
                    sheet.Cells[row, 3].Value = usage.Description;
                    sheet.Cells[row, 4].Value = usage.QuantityUsed;
                    sheet.Cells[row, 5].Value = usage.TotalCost;
                    row++;
                }

                sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
                return File(package.GetAsByteArray(), ExcelContentType, "part-usage-" + reportYear + ".xlsx");
            }
        }

        /// <summary>Writes the month's closed work orders to the exports folder on the server's disk and reports the path.</summary>
        [HttpPost]
        public JsonResult SaveMonthlyExport(int year, int month)
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can run the monthly export." });
            }

            if (month < 1 || month > 12)
            {
                return Json(new { success = false, message = "Month must be 1 to 12." });
            }

            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);
            var orders = db.WorkOrders.Where(w => w.ClosedOn >= start && w.ClosedOn < end).OrderBy(w => w.ClosedOn).ToList();

            var folder = Server.MapPath(ConfigurationManager.AppSettings["Fleet:ExportFolder"] ?? "~/App_Data/exports");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "closed-" + year + "-" + month.ToString("00") + ".csv");

            var csv = new StringBuilder();
            csv.AppendLine("Reference,Vehicle,Technician,ClosedOn,LabourHours,TotalCost");
            foreach (var order in orders)
            {
                csv.AppendLine(string.Join(",", new[]
                {
                    order.Reference,
                    order.Vehicle.FleetNumber,
                    order.Technician != null ? "\"" + order.Technician.FullName + "\"" : string.Empty,
                    order.ClosedOn.Value.ToString("yyyy-MM-dd"),
                    order.LabourHours.ToString("0.00"),
                    order.TotalCost.ToString("0.00")
                }));
            }

            System.IO.File.WriteAllText(path, csv.ToString(), Encoding.UTF8);
            Audit.Write(db, "Export", 0, "MonthlyExport", Path.GetFileName(path) + ", " + orders.Count + " rows");
            db.SaveChanges();

            return Json(new { success = true, file = Path.GetFileName(path), rows = orders.Count });
        }

        // ---------------------------------------------------------------- PDFs

        public ActionResult VehiclePdf(int id)
        {
            var vehicle = db.Vehicles.Find(id);
            if (vehicle == null)
            {
                return HttpNotFound();
            }

            var document = new PdfDocument();
            document.Info.Title = "Vehicle record " + vehicle.FleetNumber;
            document.Info.Author = "Marlowe Fleet";

            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);
            var heading = new XFont("Arial", 16, XFontStyle.Bold);
            var label = new XFont("Arial", 10, XFontStyle.Bold);
            var body = new XFont("Arial", 10, XFontStyle.Regular);

            double y = 50;
            gfx.DrawString("Vehicle record: " + vehicle.FleetNumber, heading, XBrushes.Black, new XPoint(40, y));
            y += 30;

            var facts = new[]
            {
                new[] { "Registration", vehicle.Registration },
                new[] { "Make and model", vehicle.Make + " " + vehicle.Model },
                new[] { "Type", vehicle.VehicleType },
                new[] { "Depot", vehicle.Depot.Name },
                new[] { "Year built", vehicle.YearBuilt.ToString() },
                new[] { "Odometer", vehicle.OdometerKm.ToString("N0") + " km" },
                new[] { "Status", vehicle.Status },
                new[] { "Acquired", Formats.Short(vehicle.AcquiredOn) }
            };
            foreach (var fact in facts)
            {
                gfx.DrawString(fact[0], label, XBrushes.Black, new XPoint(40, y));
                gfx.DrawString(fact[1], body, XBrushes.Black, new XPoint(170, y));
                y += 16;
            }

            y += 14;
            gfx.DrawString("Work orders", label, XBrushes.Black, new XPoint(40, y));
            y += 18;
            foreach (var order in vehicle.WorkOrders.OrderByDescending(w => w.OpenedOn).Take(25))
            {
                gfx.DrawString(order.Reference, body, XBrushes.Black, new XPoint(40, y));
                gfx.DrawString(Formats.Short(order.OpenedOn), body, XBrushes.Black, new XPoint(130, y));
                gfx.DrawString(order.Status, body, XBrushes.Black, new XPoint(200, y));
                gfx.DrawString(order.Title.Length > 45 ? order.Title.Substring(0, 45) + "..." : order.Title, body, XBrushes.Black, new XPoint(270, y));
                gfx.DrawString(Formats.Money(order.TotalCost), body, XBrushes.Black, new XPoint(500, y));
                y += 14;
            }

            gfx.DrawString("Printed " + DateTime.Now.ToString(Formats.DateTimeFormat) + " by " + PlatformUser.DisplayName, body, XBrushes.Gray, new XPoint(40, page.Height.Point - 40));

            using (var stream = new MemoryStream())
            {
                document.Save(stream, false);
                return File(stream.ToArray(), "application/pdf", "vehicle-" + vehicle.FleetNumber + ".pdf");
            }
        }

        public ActionResult OverdueInspectionsPdf(int? depotId)
        {
            var rows = db.usp_OverdueInspections(depotId, DateTime.Today).ToList();

            var document = new PdfDocument();
            document.Info.Title = "Overdue inspections";
            var page = document.AddPage();
            var gfx = XGraphics.FromPdfPage(page);
            var heading = new XFont("Arial", 16, XFontStyle.Bold);
            var body = new XFont("Arial", 10, XFontStyle.Regular);

            double y = 50;
            gfx.DrawString("Overdue inspections at " + DateTime.Today.ToString(Formats.DateFormat), heading, XBrushes.Black, new XPoint(40, y));
            y += 30;
            foreach (var row in rows)
            {
                if (y > page.Height.Point - 60)
                {
                    page = document.AddPage();
                    gfx = XGraphics.FromPdfPage(page);
                    y = 50;
                }

                gfx.DrawString(row.FleetNumber, body, XBrushes.Black, new XPoint(40, y));
                gfx.DrawString(row.Registration, body, XBrushes.Black, new XPoint(120, y));
                gfx.DrawString(row.DepotName, body, XBrushes.Black, new XPoint(200, y));
                gfx.DrawString(row.InspectionType, body, XBrushes.Black, new XPoint(340, y));
                gfx.DrawString(row.DueOn.ToString(Formats.DateFormat), body, XBrushes.Black, new XPoint(430, y));
                gfx.DrawString(row.DaysOverdue + " days", body, XBrushes.Black, new XPoint(500, y));
                y += 14;
            }

            using (var stream = new MemoryStream())
            {
                document.Save(stream, false);
                return File(stream.ToArray(), "application/pdf", "overdue-inspections.pdf");
            }
        }

        // ---------------------------------------------------------------- email

        /// <summary>Sends each technician a list of their overdue work orders, and the supervisors a summary.</summary>
        [HttpPost]
        public JsonResult EmailOverdueDigest()
        {
            if (!Access.CanManage())
            {
                return Json(new { success = false, message = "Only a supervisor can send the digest." });
            }

            var today = DateTime.Today;
            var overdue = db.WorkOrders
                .Where(w => (w.Status == "Open" || w.Status == "InProgress" || w.Status == "OnHold") && w.DueOn < today && w.TechnicianId != null)
                .ToList();

            var sent = 0;
            var failed = 0;
            using (var smtp = new SmtpClient())
            {
                foreach (var group in overdue.GroupBy(w => w.Technician))
                {
                    if (string.IsNullOrEmpty(group.Key.Email))
                    {
                        continue;
                    }

                    var text = new StringBuilder();
                    text.AppendLine("Hello " + group.Key.FullName + ",");
                    text.AppendLine();
                    text.AppendLine("These work orders assigned to you are past their due date:");
                    foreach (var order in group.OrderBy(w => w.DueOn))
                    {
                        text.AppendLine("  " + order.Reference + "  " + order.Vehicle.FleetNumber + "  due " + Formats.Short(order.DueOn) + "  " + order.Title);
                    }

                    try
                    {
                        var message = new MailMessage(ConfigurationManager.AppSettings["Fleet:DigestFrom"], group.Key.Email)
                        {
                            Subject = "Overdue work orders: " + group.Count(),
                            Body = text.ToString()
                        };
                        var copyTo = ConfigurationManager.AppSettings["Fleet:DigestCopyTo"];
                        if (!string.IsNullOrEmpty(copyTo))
                        {
                            message.CC.Add(copyTo);
                        }

                        smtp.Send(message);
                        sent++;
                    }
                    catch (Exception ex)
                    {
                        ErrorSignal.FromCurrentContext().Raise(ex);
                        failed++;
                    }
                }
            }

            Audit.Write(db, "Digest", 0, "Sent", sent + " sent, " + failed + " failed");
            db.SaveChanges();
            return Json(new { success = failed == 0, sent, failed, overdue = overdue.Count });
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
