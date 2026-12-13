using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Filters;
using Pinecrest.Bookings.Web.Infrastructure;
using Pinecrest.Bookings.Web.Models;
using Pinecrest.Bookings.Web.Services;

namespace Pinecrest.Bookings.Web.Controllers
{
    public class BookingsController : Controller
    {
        private readonly BookingsEntities db;
        private readonly IBookingService bookings;

        public BookingsController(BookingsEntities db, IBookingService bookings)
        {
            this.db = db;
            this.bookings = bookings;
        }

        // GET calendar/2030-03-06
        public ActionResult Index(string date)
        {
            var day = ParseDay(date) ?? DateTime.Today;
            var page = new CalendarPage
            {
                Day = day,
                OpeningHour = SiteSettings.OpeningHour,
                ClosingHour = SiteSettings.ClosingHour,
                CanBook = CurrentUser.IsStaff,
                Rooms = db.Rooms.Where(r => r.IsActive).OrderBy(r => r.Name).ToList()
                    .Select(r => new RoomSummary { RoomId = r.RoomId, Name = r.Name, Capacity = r.Capacity, HourlyRate = r.HourlyRate, HasProjector = r.HasProjector, IsActive = r.IsActive })
                    .ToList(),
                Bookings = bookings.ForDay(day)
            };
            return View(page);
        }

        // Newer endpoint: Json.NET, camelCase, ISO dates.
        public ActionResult Day(string date)
        {
            var day = ParseDay(date) ?? DateTime.Today;
            return new JsonNetResult(new { day, bookings = bookings.ForDay(day) });
        }

        // Older endpoint: the MVC serializer, PascalCase, /Date(...)/ values. The home page and the calendar header both read it.
        public JsonResult Availability(string date)
        {
            var day = ParseDay(date) ?? DateTime.Today;
            var rows = db.usp_RoomAvailability(day).ToList();
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public JsonResult FreeTimes(int roomId, string date)
        {
            var day = ParseDay(date) ?? DateTime.Today;
            var next = day.AddDays(1);
            var booked = db.Bookings
                .Where(b => b.RoomId == roomId && b.Status != "Cancelled" && b.StartsAt >= day && b.StartsAt < next)
                .ToList()
                .Select(b => Tuple.Create(b.StartsAt, b.EndsAt));
            var free = SlotCalculator.FreeRanges(day, SiteSettings.OpeningHour, SiteSettings.ClosingHour, booked)
                .Select(r => new { From = r.Item1.ToString("HH:mm"), To = r.Item2.ToString("HH:mm") });
            return Json(free, JsonRequestBehavior.AllowGet);
        }

        [StaffOnly]
        public ActionResult Create(string date, int? roomId)
        {
            var form = new BookingForm
            {
                Date = (ParseDay(date) ?? DateTime.Today).ToString("dd/MM/yyyy"),
                From = "09:00",
                To = "10:00",
                RoomId = roomId,
                Attendees = 1
            };
            bookings.FillChoices(form);
            return View("Edit", form);
        }

        [StaffOnly]
        public ActionResult Edit(int id)
        {
            var form = bookings.Load(id);
            if (form == null)
            {
                return HttpNotFound();
            }

            return View(form);
        }

        [HttpPost]
        [StaffOnly]
        [ValidateAntiForgeryToken]
        public ActionResult Save(BookingForm form)
        {
            if (ModelState.IsValid)
            {
                var result = bookings.Save(form);
                if (result.Success)
                {
                    RememberRoom(form.RoomId.Value);
                    Flash.Success(result.Message);
                    return RedirectToAction("Index", new { date = DateTime.ParseExact(form.Date, "dd/MM/yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd") });
                }

                ModelState.AddModelError(string.Empty, result.Message);
            }

            bookings.FillChoices(form);
            return View("Edit", form);
        }

        [HttpPost]
        [StaffOnly]
        public JsonResult Quote(BookingForm form)
        {
            string problem;
            var cost = bookings.Quote(form, out problem);
            return Json(new { Success = problem == null, Message = problem, Cost = cost, CostText = cost.ToString("N2") });
        }

        [HttpPost]
        [StaffOnly]
        [LogAction("Confirm booking")]
        public JsonResult Confirm(int id)
        {
            return Json(bookings.Confirm(id));
        }

        [HttpPost]
        [ManagerOnly]
        public JsonResult Cancel(int id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return Json(ServiceResult.Fail("Give a reason for cancelling."));
            }

            return Json(bookings.Cancel(id, reason));
        }

        private void RememberRoom(int roomId)
        {
            var room = db.Rooms.Find(roomId);
            if (room == null)
            {
                return;
            }

            var recent = Session["RecentRooms"] as List<string> ?? new List<string>();
            recent.Remove(room.Name);
            recent.Insert(0, room.Name);
            Session["RecentRooms"] = recent.Take(3).ToList();
        }

        private static DateTime? ParseDay(string text)
        {
            DateTime parsed;
            return DateTime.TryParseExact(text, new[] { "yyyy-MM-dd", "dd/MM/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                ? parsed
                : (DateTime?)null;
        }
    }
}
