using System.Linq;
using System.Web.Mvc;
using Fenwick.Permits.Web.Data;
using Tidewater.Platform;

namespace Fenwick.Permits.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly PermitsEntities db;

        public HomeController(PermitsEntities db)
        {
            this.db = db;
        }

        public ActionResult Index(string status)
        {
            if (!PlatformUser.HasAnyRole("Permits.Officer", "Permits.Admin"))
            {
                return View("Welcome");
            }
            ViewBag.Status = status ?? "Submitted";
            return View(db.usp_PermitQueue(status ?? "Submitted").ToList());
        }
    }
}
