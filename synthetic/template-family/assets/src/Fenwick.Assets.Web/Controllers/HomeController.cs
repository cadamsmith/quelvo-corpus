using System.Configuration;
using System.Linq;
using System.Web.Mvc;
using Fenwick.Assets.Data.Repositories;

namespace Fenwick.Assets.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IAssetRepository assets;

        public HomeController(IAssetRepository assets)
        {
            this.assets = assets;
        }

        public ActionResult Index()
        {
            var byLocation = assets.CountByLocation();
            var window = int.Parse(ConfigurationManager.AppSettings["Assets:MaintenanceWindowDays"]);
            ViewBag.TotalAssets = byLocation.Sum(l => l.AssetCount);
            ViewBag.DueForMaintenance = assets.DueForMaintenance(window).Count;
            return View(byLocation);
        }
    }
}
