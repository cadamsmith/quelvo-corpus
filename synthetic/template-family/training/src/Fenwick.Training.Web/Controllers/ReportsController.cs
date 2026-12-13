using System.Configuration;
using System.IO;
using System.Text;
using System.Web.Mvc;
using Fenwick.Training.Web.Infrastructure;
using Fenwick.Training.Web.Services;

namespace Fenwick.Training.Web.Controllers
{
    public class ReportsController : Controller
    {
        private readonly ITrainingService training;

        public ReportsController(ITrainingService training)
        {
            this.training = training;
        }

        // GET: Reports/Expiring?days=60
        public ActionResult Expiring(int? days)
        {
            var window = days ?? int.Parse(ConfigurationManager.AppSettings["Training:ReminderDays"]);
            ViewBag.Days = window;
            return View(training.ExpiringCertifications(window));
        }

        // GET: Reports/ExportExpiring?days=60
        public ActionResult ExportExpiring(int? days)
        {
            var window = days ?? int.Parse(ConfigurationManager.AppSettings["Training:ReminderDays"]);
            var csv = new StringBuilder();
            csv.AppendLine("Employee,Name,Department,Course,Expires,DaysLeft");
            foreach (var row in training.ExpiringCertifications(window))
            {
                csv.AppendLine(string.Join(",", ExportFiles.Quote(row.EmployeeNumber), ExportFiles.Quote(row.FullName),
                    ExportFiles.Quote(row.DepartmentName), ExportFiles.Quote(row.CourseCode),
                    ExportFiles.Quote(row.ExpiresOn.ToString("yyyy-MM-dd")), ExportFiles.Quote(row.DaysLeft)));
            }
            var path = ExportFiles.Write("expiring", csv.ToString());
            return File(path, "text/csv", Path.GetFileName(path));
        }
    }
}
