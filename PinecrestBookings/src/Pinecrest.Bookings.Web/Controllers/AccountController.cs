using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Infrastructure;
using Pinecrest.Bookings.Web.Models;

namespace Pinecrest.Bookings.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly BookingsEntities db;

        public AccountController(BookingsEntities db)
        {
            this.db = db;
        }

        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            return View(new LoginForm { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginForm form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var user = db.AppUsers.FirstOrDefault(u => u.UserName == form.UserName);
            if (user == null)
            {
                ActivityLog.Write("Sign-in failed: unknown user " + form.UserName);
                ModelState.AddModelError(string.Empty, "The user name or password is wrong.");
                return View(form);
            }

            if (user.IsLocked)
            {
                ModelState.AddModelError(string.Empty, "This account is locked. Ask an administrator to unlock it.");
                return View(form);
            }

            if (!PasswordHasher.Verify(user.PasswordSalt, form.Password, user.PasswordHash))
            {
                user.FailedSignIns++;
                if (user.FailedSignIns >= SiteSettings.MaxFailedSignIns)
                {
                    user.IsLocked = true;
                }

                db.SaveChanges();
                ActivityLog.Write("Sign-in failed: wrong password for " + form.UserName);
                ModelState.AddModelError(string.Empty, "The user name or password is wrong.");
                return View(form);
            }

            user.FailedSignIns = 0;
            user.LastSignInOn = DateTime.Now;
            db.SaveChanges();

            // The role travels in the ticket; CurrentUser reads it back on every request.
            var ticket = new FormsAuthenticationTicket(
                1,
                user.UserName,
                DateTime.Now,
                DateTime.Now.AddMinutes(FormsAuthentication.Timeout.TotalMinutes),
                form.RememberMe,
                user.Role,
                FormsAuthentication.FormsCookiePath);
            var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket))
            {
                HttpOnly = true,
                Path = FormsAuthentication.FormsCookiePath
            };
            if (form.RememberMe)
            {
                cookie.Expires = ticket.Expiration;
            }

            Response.Cookies.Add(cookie);
            Session["DisplayName"] = user.DisplayName;
            ActivityLog.Write("Signed in as " + user.Role);

            if (!string.IsNullOrEmpty(form.ReturnUrl) && Url.IsLocalUrl(form.ReturnUrl))
            {
                return Redirect(form.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            ActivityLog.Write("Signed out");
            FormsAuthentication.SignOut();
            Session.Abandon();
            return RedirectToAction("Login");
        }
    }
}
