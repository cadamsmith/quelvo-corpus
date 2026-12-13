using System;
using System.IO;
using System.Text;
using System.Web.Mvc;
using Fenwick.Assets.Data.Repositories;
using Fenwick.Assets.Web.Infrastructure;

namespace Fenwick.Assets.Web.Controllers
{
    public class ReportsController : Controller
    {
        private readonly IAssetRepository assets;

        public ReportsController(IAssetRepository assets)
        {
            this.assets = assets;
        }

        // GET: Reports/Depreciation?asOf=2021-03-31
        public ActionResult Depreciation(DateTime? asOf)
        {
            var date = asOf ?? DateTime.Today;
            ViewBag.AsOf = date;
            return View(assets.Depreciation(date));
        }

        // GET: Reports/ExportDepreciation?asOf=2021-03-31
        public ActionResult ExportDepreciation(DateTime? asOf)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Tag,Category,Purchased,Cost,AgeYears,BookValue");
            foreach (var row in assets.Depreciation(asOf ?? DateTime.Today))
            {
                csv.AppendLine(string.Join(",", ExportFiles.Quote(row.AssetTag), ExportFiles.Quote(row.CategoryName),
                    ExportFiles.Quote(row.PurchasedOn.ToString("yyyy-MM-dd")), ExportFiles.Quote(row.PurchaseCost),
                    ExportFiles.Quote(row.AgeYears), ExportFiles.Quote(row.BookValue)));
            }
            var path = ExportFiles.Write("depreciation", csv.ToString());
            return File(path, "text/csv", Path.GetFileName(path));
        }

        // GET: Reports/Template
        public ActionResult Template()
        {
            var path = Server.MapPath("~/App_Data/templates/depreciation.csv");
            return File(path, "text/csv", "depreciation-template.csv");
        }
    }
}
