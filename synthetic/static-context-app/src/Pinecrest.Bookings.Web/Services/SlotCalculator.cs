using System;
using System.Collections.Generic;
using System.Linq;

namespace Pinecrest.Bookings.Web.Services
{
    public static class SlotCalculator
    {
        public static bool Overlaps(DateTime firstStart, DateTime firstEnd, DateTime secondStart, DateTime secondEnd)
        {
            return firstStart < secondEnd && secondStart < firstEnd;
        }

        public static DateTime RoundDownToSlot(DateTime value, int slotMinutes)
        {
            var minutes = value.Minute - (value.Minute % slotMinutes);
            return new DateTime(value.Year, value.Month, value.Day, value.Hour, minutes, 0);
        }

        public static bool IsOnSlotBoundary(DateTime value, int slotMinutes)
        {
            return value.Second == 0 && value.Minute % slotMinutes == 0;
        }

        /// <summary>The gaps between bookings within opening hours, earliest first.</summary>
        public static IList<Tuple<DateTime, DateTime>> FreeRanges(DateTime day, int openingHour, int closingHour, IEnumerable<Tuple<DateTime, DateTime>> booked)
        {
            var open = day.Date.AddHours(openingHour);
            var close = day.Date.AddHours(closingHour);
            var free = new List<Tuple<DateTime, DateTime>>();
            var cursor = open;

            foreach (var range in booked.OrderBy(b => b.Item1))
            {
                if (range.Item1 > cursor)
                {
                    free.Add(Tuple.Create(cursor, range.Item1 < close ? range.Item1 : close));
                }

                if (range.Item2 > cursor)
                {
                    cursor = range.Item2;
                }

                if (cursor >= close)
                {
                    return free;
                }
            }

            if (cursor < close)
            {
                free.Add(Tuple.Create(cursor, close));
            }

            return free;
        }
    }
}
