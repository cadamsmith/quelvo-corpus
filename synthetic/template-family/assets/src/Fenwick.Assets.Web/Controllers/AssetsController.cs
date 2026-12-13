using System.Net;
using System.Web.Mvc;
using Fenwick.Assets.Data.Repositories;
using Fenwick.Assets.Web.Infrastructure;
using Fenwick.Assets.Web.Models;
using Tidewater.Platform;

namespace Fenwick.Assets.Web.Controllers
{
    public class AssetsController : Controller
    {
        private readonly IAssetRepository assets;

        public AssetsController(IAssetRepository assets)
        {
            this.assets = assets;
        }

        // GET: Assets?search=LAP&page=2
        public ActionResult Index(string search, int page = 1)
        {
            int total;
            var items = assets.Page(search, page, AppSettings.PageSize, out total);
            var model = new AssetListModel
            {
                Search = search,
                Items = items,
                Pager = new PagerModel { Page = page, PageSize = AppSettings.PageSize, Total = total, Action = "Index", Search = search }
            };
            return View(model);
        }

        // GET: Assets/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            var asset = assets.Find(id.Value);
            if (asset == null)
            {
                return HttpNotFound();
            }
            ViewBag.EmployeeId = new SelectList(assets.ActiveEmployees(), "EmployeeId", "FullName");
            return View(asset);
        }

        // POST: Assets/Assign/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Assign(int id, int employeeId, string notes)
        {
            if (!PlatformUser.HasAnyRole("Assets.Manager", "Assets.Admin"))
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            }
            assets.Assign(id, employeeId, notes);
            return RedirectToAction("Details", new { id = id });
        }
    }
}
