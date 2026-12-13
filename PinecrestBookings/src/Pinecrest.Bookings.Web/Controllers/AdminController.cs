using System;
using System.Linq;
using System.Web.Mvc;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Filters;
using Pinecrest.Bookings.Web.Infrastructure;
using Pinecrest.Bookings.Web.Models;

namespace Pinecrest.Bookings.Web.Controllers
{
    [AdminOnly]
    public class AdminController : Controller
    {
        private static readonly string[] Roles = { CurrentUser.Staff, CurrentUser.Manager, CurrentUser.Admin };

        private readonly BookingsEntities db;

        public AdminController(BookingsEntities db)
        {
            this.db = db;
        }

        public ActionResult Index()
        {
            ViewBag.Users = db.AppUsers.OrderBy(u => u.UserName).ToList();
            ViewBag.Roles = Roles;
            ViewBag.Activity = ActivityLog.Tail(40);
            ViewBag.Revenue = db.usp_MonthlyRevenue(DateTime.Today.Year).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveUser(string userName, string displayName, string role, string password)
        {
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(displayName) || !Roles.Contains(role))
            {
                Flash.Error("A user needs a user name, a display name and a role.");
                return RedirectToAction("Index");
            }

            userName = userName.Trim().ToLowerInvariant();
            var user = db.AppUsers.FirstOrDefault(u => u.UserName == userName);
            if (user == null)
            {
                if (string.IsNullOrEmpty(password) || password.Length < 10)
                {
                    Flash.Error("A new user needs a password of at least 10 characters.");
                    return RedirectToAction("Index");
                }

                user = db.AppUsers.Add(new AppUser { UserName = userName, IsLocked = false, FailedSignIns = 0 });
            }

            user.DisplayName = displayName.Trim();
            user.Role = role;
            if (!string.IsNullOrEmpty(password))
            {
                user.PasswordSalt = PasswordHasher.NewSalt();
                user.PasswordHash = PasswordHasher.Hash(user.PasswordSalt, password);
            }

            db.SaveChanges();
            ActivityLog.Write("Saved user " + userName + " as " + role);
            Flash.Success("Saved " + userName + ".");
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Unlock(int id)
        {
            var user = db.AppUsers.Find(id);
            if (user != null)
            {
                user.IsLocked = false;
                user.FailedSignIns = 0;
                db.SaveChanges();
                ActivityLog.Write("Unlocked " + user.UserName);
                Flash.Success("Unlocked " + user.UserName + ".");
            }

            return RedirectToAction("Index");
        }

        public JsonResult Revenue(int? year)
        {
            return Json(db.usp_MonthlyRevenue(year ?? DateTime.Today.Year).ToList(), JsonRequestBehavior.AllowGet);
        }

        public ActionResult ActivityFile()
        {
            var path = RequestInfo.MapPath(SiteSettings.ActivityLogPath);
            if (!System.IO.File.Exists(path))
            {
                return HttpNotFound();
            }

            return File(path, "text/plain", "activity-" + DateTime.Today.ToString("yyyyMMdd") + ".log");
        }
    }
}
