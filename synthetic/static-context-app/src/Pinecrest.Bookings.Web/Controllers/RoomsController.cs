using System.Linq;
using System.Web.Mvc;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Filters;
using Pinecrest.Bookings.Web.Infrastructure;
using Pinecrest.Bookings.Web.Models;

namespace Pinecrest.Bookings.Web.Controllers
{
    public class RoomsController : Controller
    {
        private readonly BookingsEntities db;

        public RoomsController(BookingsEntities db)
        {
            this.db = db;
        }

        public ActionResult Index()
        {
            ViewBag.CanManage = CurrentUser.IsManager;
            return View();
        }

        public ActionResult List(bool includeInactive = false)
        {
            var rooms = db.Rooms.Where(r => includeInactive || r.IsActive).OrderBy(r => r.Name).ToList()
                .Select(r => new RoomSummary { RoomId = r.RoomId, Name = r.Name, Capacity = r.Capacity, HourlyRate = r.HourlyRate, HasProjector = r.HasProjector, IsActive = r.IsActive });
            return new JsonNetResult(rooms);
        }

        [HttpPost]
        [ManagerOnly]
        public ActionResult Save(RoomSummary input)
        {
            if (string.IsNullOrWhiteSpace(input.Name) || input.Capacity < 1 || input.HourlyRate < 0)
            {
                return new JsonNetResult(ServiceResult.Fail("A room needs a name, a capacity and an hourly rate."));
            }

            var room = input.RoomId == 0 ? db.Rooms.Add(new Room { IsActive = true }) : db.Rooms.Find(input.RoomId);
            if (room == null)
            {
                return new JsonNetResult(ServiceResult.Fail("Room not found."));
            }

            room.Name = input.Name.Trim();
            room.Capacity = input.Capacity;
            room.HourlyRate = input.HourlyRate;
            room.HasProjector = input.HasProjector;
            db.SaveChanges();

            CacheHelper.Remove("rooms.active");
            ActivityLog.Write("Saved room " + room.Name);
            return new JsonNetResult(ServiceResult.Ok(room.RoomId));
        }

        [HttpPost]
        [ManagerOnly]
        public ActionResult SetActive(int id, bool active)
        {
            var room = db.Rooms.Find(id);
            if (room == null)
            {
                return new JsonNetResult(ServiceResult.Fail("Room not found."));
            }

            if (!active && room.Bookings.Any(b => b.Status != "Cancelled" && b.StartsAt > System.DateTime.Now))
            {
                return new JsonNetResult(ServiceResult.Fail("Move or cancel this room's future bookings first."));
            }

            room.IsActive = active;
            db.SaveChanges();
            CacheHelper.Remove("rooms.active");
            ActivityLog.Write((active ? "Reopened room " : "Closed room ") + room.Name);
            return new JsonNetResult(ServiceResult.Ok(id));
        }
    }
}
