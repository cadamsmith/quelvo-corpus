using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;

namespace Pinecrest.Bookings.Web.Models
{
    public class LoginForm
    {
        [Required(ErrorMessage = "Enter your user name.")]
        [Display(Name = "User name")]
        public string UserName { get; set; }

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Display(Name = "Keep me signed in on this computer")]
        public bool RememberMe { get; set; }

        public string ReturnUrl { get; set; }
    }

    public class BookingForm
    {
        public int BookingId { get; set; }

        [Required(ErrorMessage = "Choose a room.")]
        [Display(Name = "Room")]
        public int? RoomId { get; set; }

        [Required(ErrorMessage = "Choose a member.")]
        [Display(Name = "Member")]
        public int? MemberId { get; set; }

        [Required(ErrorMessage = "Give the booking a title.")]
        [StringLength(100)]
        public string Title { get; set; }

        [Required(ErrorMessage = "Enter the date.")]
        [Display(Name = "Date (dd/mm/yyyy)")]
        [RegularExpression(@"^\d{2}/\d{2}/\d{4}$", ErrorMessage = "Use the form dd/mm/yyyy.")]
        public string Date { get; set; }

        [Required]
        [Display(Name = "From (hh:mm)")]
        [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Use the form hh:mm.")]
        public string From { get; set; }

        [Required]
        [Display(Name = "To (hh:mm)")]
        [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Use the form hh:mm.")]
        public string To { get; set; }

        [Range(1, 500, ErrorMessage = "Attendees must be between 1 and 500.")]
        public int Attendees { get; set; }

        [Display(Name = "Hold as tentative")]
        public bool Tentative { get; set; }

        [DataType(DataType.MultilineText)]
        public string Notes { get; set; }

        /// <summary>Equipment item id to quantity, posted as Equipment[3]=2.</summary>
        public Dictionary<int, int> Equipment { get; set; }

        // Filled by the controller for the drop-downs; never posted.
        public IEnumerable<SelectListItem> Rooms { get; set; }
        public IEnumerable<SelectListItem> Members { get; set; }
        public IList<EquipmentChoice> EquipmentChoices { get; set; }
    }

    public class EquipmentChoice
    {
        public int EquipmentItemId { get; set; }
        public string Name { get; set; }
        public decimal DailyRate { get; set; }
        public int QuantityOwned { get; set; }
        public int Quantity { get; set; }
    }

    /// <summary>One booking as the calendar screen shows it. Serialized with Json.NET, so names arrive camelCased.</summary>
    public class BookingSummary
    {
        public int BookingId { get; set; }
        public int RoomId { get; set; }
        public string RoomName { get; set; }
        public string MemberName { get; set; }
        public string Title { get; set; }
        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
        public int Attendees { get; set; }
        public string Status { get; set; }
        public decimal Cost { get; set; }
        public bool CanCancel { get; set; }
    }

    public class CalendarPage
    {
        public DateTime Day { get; set; }
        public int OpeningHour { get; set; }
        public int ClosingHour { get; set; }
        public bool CanBook { get; set; }
        public IList<RoomSummary> Rooms { get; set; }
        public IList<BookingSummary> Bookings { get; set; }
    }

    public class RoomSummary
    {
        public int RoomId { get; set; }
        public string Name { get; set; }
        public int Capacity { get; set; }
        public decimal HourlyRate { get; set; }
        public bool HasProjector { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>One member as the members screen shows it. Serialized with JavaScriptSerializer: PascalCase names, /Date(...)/ values.</summary>
    public class MemberRow
    {
        public int MemberId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string MembershipType { get; set; }
        public DateTime JoinedOn { get; set; }
        public bool IsActive { get; set; }
        public int UpcomingBookings { get; set; }
    }

    public class ServiceResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int Id { get; set; }

        public static ServiceResult Ok(int id, string message = null)
        {
            return new ServiceResult { Success = true, Id = id, Message = message };
        }

        public static ServiceResult Fail(string message)
        {
            return new ServiceResult { Success = false, Message = message };
        }
    }
}
