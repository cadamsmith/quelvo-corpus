using System.Web.Mvc;
using Fenwick.Training.Web.Infrastructure;
using Fenwick.Training.Web.Services;

namespace Fenwick.Training.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ITrainingService training;

        public HomeController(ITrainingService training)
        {
            this.training = training;
        }

        public ActionResult Index()
        {
            ViewBag.Environment = AppSettings.Environment;
            return View(training.GetDashboard());
        }
    }
}
