using System;
using System.Collections.Generic;
using System.Linq;

namespace Pinecrest.Bookings.Web.Services
{
    /// <summary>The price of a booking. No database and no request: the only class with unit tests.</summary>
    public static class PricingCalculator
    {
        public const decimal EveningSurcharge = 0.15m;
        public const decimal WeekendSurcharge = 0.25m;
        public const int EveningStartsAtHour = 18;

        public static decimal MemberDiscount(string membershipType)
        {
            switch (membershipType)
            {
                case "Concession":
                    return 0.20m;
                case "Patron":
                    return 0.10m;
                default:
                    return 0m;
            }
        }

        public static decimal RoomCost(decimal hourlyRate, DateTime startsAt, DateTime endsAt)
        {
            if (endsAt <= startsAt)
            {
                throw new ArgumentException("A booking must end after it starts.");
            }

            var hours = (decimal)(endsAt - startsAt).TotalMinutes / 60m;
            var cost = hourlyRate * hours;

            if (startsAt.DayOfWeek == DayOfWeek.Saturday || startsAt.DayOfWeek == DayOfWeek.Sunday)
            {
                cost += cost * WeekendSurcharge;
            }
            else if (startsAt.Hour >= EveningStartsAtHour)
            {
                cost += cost * EveningSurcharge;
            }

            return cost;
        }

        /// <summary>Equipment is charged per day, whatever the length of the booking.</summary>
        public static decimal EquipmentCost(IEnumerable<KeyValuePair<decimal, int>> dailyRatesAndQuantities)
        {
            return dailyRatesAndQuantities.Sum(pair => pair.Key * pair.Value);
        }

        public static decimal Total(decimal roomCost, decimal equipmentCost, string membershipType)
        {
            // The discount applies to the room only.
            var discounted = roomCost * (1m - MemberDiscount(membershipType));
            return Math.Round(discounted + equipmentCost, 2, MidpointRounding.AwayFromZero);
        }
    }
}
