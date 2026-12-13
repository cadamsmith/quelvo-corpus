using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Infrastructure;
using Pinecrest.Bookings.Web.Models;

namespace Pinecrest.Bookings.Web.Services
{
    /// <summary>
    /// Booking rules and persistence. Resolved per request by Autofac, but it still reaches for the
    /// static CurrentUser, SiteSettings and ActivityLog, so it only works inside a web request.
    /// </summary>
    public class BookingService : IBookingService
    {
        private readonly BookingsEntities db;

        public BookingService(BookingsEntities db)
        {
            this.db = db;
        }

        public IList<BookingSummary> ForDay(DateTime day)
        {
            var start = day.Date;
            var end = start.AddDays(1);
            var canCancel = CurrentUser.IsManager;

            return db.Bookings
                .Where(b => b.StartsAt >= start && b.StartsAt < end)
                .OrderBy(b => b.StartsAt)
                .ToList()
                .Select(b => new BookingSummary
                {
                    BookingId = b.BookingId,
                    RoomId = b.RoomId,
                    RoomName = b.Room.Name,
                    MemberName = b.Member.FullName,
                    Title = b.Title,
                    StartsAt = b.StartsAt,
                    EndsAt = b.EndsAt,
                    Attendees = b.Attendees,
                    Status = b.Status,
                    Cost = b.Cost,
                    CanCancel = canCancel && b.Status != "Cancelled"
                })
                .ToList();
        }

        public BookingForm Load(int bookingId)
        {
            var booking = db.Bookings.Find(bookingId);
            if (booking == null)
            {
                return null;
            }

            var form = new BookingForm
            {
                BookingId = booking.BookingId,
                RoomId = booking.RoomId,
                MemberId = booking.MemberId,
                Title = booking.Title,
                Date = booking.StartsAt.ToString("dd/MM/yyyy"),
                From = booking.StartsAt.ToString("HH:mm"),
                To = booking.EndsAt.ToString("HH:mm"),
                Attendees = booking.Attendees,
                Tentative = booking.Status == "Tentative",
                Notes = booking.Notes,
                Equipment = booking.Equipment.ToDictionary(e => e.EquipmentItemId, e => e.Quantity)
            };
            FillChoices(form);
            return form;
        }

        public void FillChoices(BookingForm form)
        {
            var rooms = CacheHelper.GetOrAdd("rooms.active", 10, () => db.Rooms.Where(r => r.IsActive).OrderBy(r => r.Name).ToList()
                .Select(r => new RoomSummary { RoomId = r.RoomId, Name = r.Name, Capacity = r.Capacity, HourlyRate = r.HourlyRate, HasProjector = r.HasProjector, IsActive = true }).ToList());

            form.Rooms = rooms.Select(r => new SelectListItem { Value = r.RoomId.ToString(), Text = r.Name + " (seats " + r.Capacity + ")" });
            form.Members = db.Members.Where(m => m.IsActive || m.MemberId == form.MemberId).OrderBy(m => m.FullName).ToList()
                .Select(m => new SelectListItem { Value = m.MemberId.ToString(), Text = m.FullName + " - " + m.MembershipType });

            var chosen = form.Equipment ?? new Dictionary<int, int>();
            form.EquipmentChoices = db.EquipmentItems.OrderBy(e => e.Name).ToList().Select(e => new EquipmentChoice
            {
                EquipmentItemId = e.EquipmentItemId,
                Name = e.Name,
                DailyRate = e.DailyRate,
                QuantityOwned = e.QuantityOwned,
                Quantity = chosen.ContainsKey(e.EquipmentItemId) ? chosen[e.EquipmentItemId] : 0
            }).ToList();
        }

        public decimal Quote(BookingForm form, out string problem)
        {
            DateTime startsAt;
            DateTime endsAt;
            problem = ParseTimes(form, out startsAt, out endsAt);
            if (problem != null)
            {
                return 0m;
            }

            if (form.RoomId == null || form.MemberId == null)
            {
                problem = "Choose a room and a member.";
                return 0m;
            }

            var room = db.Rooms.Find(form.RoomId);
            var member = db.Members.Find(form.MemberId);
            if (room == null || member == null)
            {
                problem = "Choose a room and a member.";
                return 0m;
            }

            return Price(room, member, startsAt, endsAt, form.Equipment);
        }

        public ServiceResult Save(BookingForm form)
        {
            DateTime startsAt;
            DateTime endsAt;
            var problem = ParseTimes(form, out startsAt, out endsAt);
            if (problem != null)
            {
                return ServiceResult.Fail(problem);
            }

            if (form.RoomId == null || form.MemberId == null)
            {
                return ServiceResult.Fail("Choose a room and a member.");
            }

            var room = db.Rooms.Find(form.RoomId);
            var member = db.Members.Find(form.MemberId);
            if (room == null || !room.IsActive)
            {
                return ServiceResult.Fail("That room is not available for booking.");
            }

            if (member == null || !member.IsActive)
            {
                return ServiceResult.Fail("That member is not active.");
            }

            if (form.Attendees > room.Capacity)
            {
                return ServiceResult.Fail(room.Name + " seats " + room.Capacity + " at most.");
            }

            if (startsAt < DateTime.Now && !CurrentUser.IsManager)
            {
                return ServiceResult.Fail("Only a manager can enter a booking in the past.");
            }

            var clash = db.Bookings
                .Where(b => b.RoomId == room.RoomId && b.BookingId != form.BookingId && b.Status != "Cancelled")
                .Where(b => b.StartsAt < endsAt && startsAt < b.EndsAt)
                .OrderBy(b => b.StartsAt)
                .FirstOrDefault();
            if (clash != null)
            {
                return ServiceResult.Fail(room.Name + " is already booked " + clash.StartsAt.ToString("HH:mm") + " to " + clash.EndsAt.ToString("HH:mm") + " (" + clash.Title + ").");
            }

            var equipment = (form.Equipment ?? new Dictionary<int, int>()).Where(e => e.Value > 0).ToDictionary(e => e.Key, e => e.Value);
            foreach (var wanted in equipment)
            {
                var item = db.EquipmentItems.Find(wanted.Key);
                if (item == null)
                {
                    return ServiceResult.Fail("Unknown equipment.");
                }

                var day = startsAt.Date;
                var nextDay = day.AddDays(1);
                var alreadyOut = db.BookingEquipments
                    .Where(e => e.EquipmentItemId == item.EquipmentItemId && e.BookingId != form.BookingId && e.Booking.Status != "Cancelled")
                    .Where(e => e.Booking.StartsAt >= day && e.Booking.StartsAt < nextDay)
                    .Sum(e => (int?)e.Quantity) ?? 0;
                if (alreadyOut + wanted.Value > item.QuantityOwned)
                {
                    return ServiceResult.Fail("Only " + (item.QuantityOwned - alreadyOut) + " of '" + item.Name + "' free that day.");
                }
            }

            Booking booking;
            if (form.BookingId == 0)
            {
                booking = new Booking { CreatedBy = CurrentUser.Name, CreatedOn = DateTime.Now };
                db.Bookings.Add(booking);
            }
            else
            {
                booking = db.Bookings.Find(form.BookingId);
                if (booking == null)
                {
                    return ServiceResult.Fail("That booking no longer exists.");
                }

                if (booking.Status == "Cancelled")
                {
                    return ServiceResult.Fail("A cancelled booking cannot be changed.");
                }

                foreach (var old in booking.Equipment.ToList())
                {
                    db.BookingEquipments.Remove(old);
                }
            }

            booking.RoomId = room.RoomId;
            booking.MemberId = member.MemberId;
            booking.Title = form.Title.Trim();
            booking.StartsAt = startsAt;
            booking.EndsAt = endsAt;
            booking.Attendees = form.Attendees;
            booking.Status = form.Tentative ? "Tentative" : "Confirmed";
            booking.Notes = form.Notes;
            booking.Cost = Price(room, member, startsAt, endsAt, equipment);
            foreach (var wanted in equipment)
            {
                booking.Equipment.Add(new BookingEquipment { EquipmentItemId = wanted.Key, Quantity = wanted.Value });
            }

            db.SaveChanges();
            ActivityLog.Write((form.BookingId == 0 ? "Booked " : "Changed booking ") + booking.BookingId + ": " + room.Name + " " + startsAt.ToString("dd/MM/yyyy HH:mm"));
            return ServiceResult.Ok(booking.BookingId, "Saved. The cost is " + booking.Cost.ToString("N2") + ".");
        }

        public ServiceResult Cancel(int bookingId, string reason)
        {
            var booking = db.Bookings.Find(bookingId);
            if (booking == null || booking.Status == "Cancelled")
            {
                return ServiceResult.Fail("That booking is not active.");
            }

            booking.Status = "Cancelled";
            booking.Cost = 0m;
            booking.Notes = ((booking.Notes ?? string.Empty) + Environment.NewLine + "Cancelled by " + CurrentUser.Name + ": " + reason).Trim();
            db.SaveChanges();
            ActivityLog.Write("Cancelled booking " + bookingId + ": " + reason);
            return ServiceResult.Ok(bookingId);
        }

        public ServiceResult Confirm(int bookingId)
        {
            var booking = db.Bookings.Find(bookingId);
            if (booking == null || booking.Status != "Tentative")
            {
                return ServiceResult.Fail("Only a tentative booking can be confirmed.");
            }

            booking.Status = "Confirmed";
            db.SaveChanges();
            ActivityLog.Write("Confirmed booking " + bookingId);
            return ServiceResult.Ok(bookingId);
        }

        private decimal Price(Room room, Member member, DateTime startsAt, DateTime endsAt, IDictionary<int, int> equipment)
        {
            var roomCost = PricingCalculator.RoomCost(room.HourlyRate, startsAt, endsAt);
            var lines = new List<KeyValuePair<decimal, int>>();
            foreach (var wanted in (equipment ?? new Dictionary<int, int>()).Where(e => e.Value > 0))
            {
                var item = db.EquipmentItems.Find(wanted.Key);
                if (item != null)
                {
                    lines.Add(new KeyValuePair<decimal, int>(item.DailyRate, wanted.Value));
                }
            }

            return PricingCalculator.Total(roomCost, PricingCalculator.EquipmentCost(lines), member.MembershipType);
        }

        private static string ParseTimes(BookingForm form, out DateTime startsAt, out DateTime endsAt)
        {
            startsAt = DateTime.MinValue;
            endsAt = DateTime.MinValue;
            var culture = CultureInfo.InvariantCulture;
            if (!DateTime.TryParseExact(form.Date + " " + form.From, "dd/MM/yyyy HH:mm", culture, DateTimeStyles.None, out startsAt)
                || !DateTime.TryParseExact(form.Date + " " + form.To, "dd/MM/yyyy HH:mm", culture, DateTimeStyles.None, out endsAt))
            {
                return "Enter the date as dd/mm/yyyy and the times as hh:mm.";
            }

            if (endsAt <= startsAt)
            {
                return "The booking must end after it starts.";
            }

            var slot = SiteSettings.SlotMinutes;
            if (!SlotCalculator.IsOnSlotBoundary(startsAt, slot) || !SlotCalculator.IsOnSlotBoundary(endsAt, slot))
            {
                return "Bookings start and end on " + slot + "-minute boundaries.";
            }

            if (startsAt.Hour < SiteSettings.OpeningHour || endsAt > startsAt.Date.AddHours(SiteSettings.ClosingHour))
            {
                return "The centre is open " + SiteSettings.OpeningHour + ":00 to " + SiteSettings.ClosingHour + ":00.";
            }

            return null;
        }
    }
}
