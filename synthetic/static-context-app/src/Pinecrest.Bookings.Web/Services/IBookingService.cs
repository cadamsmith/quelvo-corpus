using System;
using System.Collections.Generic;
using Pinecrest.Bookings.Web.Models;

namespace Pinecrest.Bookings.Web.Services
{
    public interface IBookingService
    {
        IList<BookingSummary> ForDay(DateTime day);

        BookingForm Load(int bookingId);

        void FillChoices(BookingForm form);

        decimal Quote(BookingForm form, out string problem);

        ServiceResult Save(BookingForm form);

        ServiceResult Cancel(int bookingId, string reason);

        ServiceResult Confirm(int bookingId);
    }
}
