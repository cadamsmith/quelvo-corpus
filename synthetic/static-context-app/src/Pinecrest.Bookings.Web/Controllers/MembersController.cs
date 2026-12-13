using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Filters;
using Pinecrest.Bookings.Web.Infrastructure;
using Pinecrest.Bookings.Web.Models;

namespace Pinecrest.Bookings.Web.Controllers
{
    public class MembersController : Controller
    {
        private static readonly string[] MembershipTypes = { "Standard", "Concession", "Patron" };

        private readonly BookingsEntities db;

        public MembersController(BookingsEntities db)
        {
            this.db = db;
        }

        public ActionResult Index()
        {
            var now = DateTime.Now;
            var rows = db.Members.OrderBy(m => m.FullName).ToList().Select(m => new MemberRow
            {
                MemberId = m.MemberId,
                FullName = m.FullName,
                Email = m.Email,
                Phone = m.Phone,
                MembershipType = m.MembershipType,
                JoinedOn = m.JoinedOn,
                IsActive = m.IsActive,
                UpcomingBookings = m.Bookings.Count(b => b.StartsAt > now && b.Status != "Cancelled")
            }).ToList();

            // This screen predates Json.NET in the project: the list is written into the page with JavaScriptSerializer.
            ViewBag.MembersJson = new JavaScriptSerializer().Serialize(rows);
            ViewBag.MembershipTypes = MembershipTypes;
            ViewBag.CanEdit = CurrentUser.IsStaff;
            ViewBag.CanDeactivate = CurrentUser.IsManager;
            return View();
        }

        public JsonResult Search(string term)
        {
            var rows = db.Members
                .Where(m => m.IsActive && (m.FullName.Contains(term) || m.Email.Contains(term)))
                .OrderBy(m => m.FullName)
                .Take(10)
                .Select(m => new { m.MemberId, m.FullName, m.MembershipType })
                .ToList();
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public JsonResult History(int id)
        {
            var rows = db.Bookings.Where(b => b.MemberId == id).OrderByDescending(b => b.StartsAt).Take(20).ToList()
                .Select(b => new { b.BookingId, b.Title, Room = b.Room.Name, b.StartsAt, b.Status, b.Cost });
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [StaffOnly]
        [ValidateAntiForgeryToken]
        public JsonResult Save(int memberId, string fullName, string email, string phone, string membershipType)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
            {
                return Json(ServiceResult.Fail("A member needs a name and an email address."));
            }

            if (!MembershipTypes.Contains(membershipType))
            {
                return Json(ServiceResult.Fail("Choose a membership type."));
            }

            email = email.Trim().ToLowerInvariant();
            if (db.Members.Any(m => m.Email == email && m.MemberId != memberId))
            {
                return Json(ServiceResult.Fail("Another member already uses that email address."));
            }

            var member = memberId == 0 ? db.Members.Add(new Member { JoinedOn = DateTime.Today, IsActive = true }) : db.Members.Find(memberId);
            if (member == null)
            {
                return Json(ServiceResult.Fail("Member not found."));
            }

            member.FullName = fullName.Trim();
            member.Email = email;
            member.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
            member.MembershipType = membershipType;
            db.SaveChanges();
            ActivityLog.Write((memberId == 0 ? "Added member " : "Changed member ") + member.MemberId);
            return Json(ServiceResult.Ok(member.MemberId));
        }

        [HttpPost]
        [ManagerOnly]
        [ValidateAntiForgeryToken]
        public JsonResult SetActive(int id, bool active)
        {
            var member = db.Members.Find(id);
            if (member == null)
            {
                return Json(ServiceResult.Fail("Member not found."));
            }

            member.IsActive = active;
            db.SaveChanges();
            ActivityLog.Write((active ? "Reactivated member " : "Deactivated member ") + id);
            return Json(ServiceResult.Ok(id));
        }
    }
}
