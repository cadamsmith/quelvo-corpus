using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using Fenwick.Permits.Web.Data;
using Fenwick.Permits.Web.Infrastructure;
using Tidewater.Platform;

namespace Fenwick.Permits.Web.Areas.Reports.Controllers
{
    public class FeesController : Controller
    {
        private readonly PermitsEntities db;

        public FeesController(PermitsEntities db)
        {
            this.db = db;
        }

        // GET: Reports/Fees?asOf=2019-03-31
        public ActionResult Index(DateTime? asOf)
        {
            PlatformUser.RequireRole("Permits.Finance");
            var date = asOf ?? DateTime.Today;
            ViewBag.AsOf = date;
            return View(db.usp_FeesDue(date).ToList());
        }

        // GET: Reports/Fees/Export?asOf=2019-03-31
        public ActionResult Export(DateTime? asOf)
        {
            PlatformUser.RequireRole("Permits.Finance");
            var csv = new StringBuilder();
            csv.AppendLine("Permit,Applicant,Fee,Amount,Paid,Outstanding,Raised");
            foreach (var row in db.usp_FeesDue(asOf ?? DateTime.Today))
            {
                csv.AppendLine(string.Join(",", ExportFiles.Quote(row.PermitNumber), ExportFiles.Quote(row.ApplicantName),
                    ExportFiles.Quote(row.FeeCode), ExportFiles.Quote(row.Amount), ExportFiles.Quote(row.Paid),
                    ExportFiles.Quote(row.Outstanding), ExportFiles.Quote(row.RaisedOn.ToString("yyyy-MM-dd"))));
            }
            var path = ExportFiles.Write("fees-due", csv.ToString());
            return File(path, "text/csv", Path.GetFileName(path));
        }
    }
}
