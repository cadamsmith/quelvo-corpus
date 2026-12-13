using System;
using System.Collections.Generic;
using NUnit.Framework;
using Pinecrest.Bookings.Web.Services;

namespace Pinecrest.Bookings.Tests
{
    [TestFixture]
    public class PricingCalculatorTests
    {
        // 6 March 2030 is a Wednesday; 9 March 2030 is a Saturday.
        private static readonly DateTime Wednesday = new DateTime(2030, 3, 6);
        private static readonly DateTime Saturday = new DateTime(2030, 3, 9);

        [Test]
        public void Weekday_daytime_is_rate_times_hours()
        {
            var cost = PricingCalculator.RoomCost(28m, Wednesday.AddHours(10), Wednesday.AddHours(12));
            Assert.AreEqual(56m, cost);
        }

        [Test]
        public void Part_hours_are_charged_pro_rata()
        {
            var cost = PricingCalculator.RoomCost(22.5m, Wednesday.AddHours(14), Wednesday.AddHours(16.5));
            Assert.AreEqual(56.25m, cost);
        }

        [Test]
        public void Weekday_evening_adds_fifteen_percent()
        {
            var cost = PricingCalculator.RoomCost(15m, Wednesday.AddHours(18), Wednesday.AddHours(19.5));
            Assert.AreEqual(25.875m, cost);
        }

        [Test]
        public void Weekend_adds_twenty_five_percent_and_no_evening_surcharge()
        {
            var cost = PricingCalculator.RoomCost(60m, Saturday.AddHours(19), Saturday.AddHours(21));
            Assert.AreEqual(150m, cost);
        }

        [Test]
        public void A_booking_that_ends_before_it_starts_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => PricingCalculator.RoomCost(10m, Wednesday.AddHours(12), Wednesday.AddHours(10)));
        }

        [TestCase("Standard", 0.00)]
        [TestCase("Concession", 0.20)]
        [TestCase("Patron", 0.10)]
        [TestCase("SomethingElse", 0.00)]
        public void Member_discount_by_membership_type(string membershipType, double expected)
        {
            Assert.AreEqual((decimal)expected, PricingCalculator.MemberDiscount(membershipType));
        }

        [Test]
        public void Equipment_is_daily_rate_times_quantity()
        {
            var lines = new List<KeyValuePair<decimal, int>>
            {
                new KeyValuePair<decimal, int>(25m, 1),
                new KeyValuePair<decimal, int>(12m, 2)
            };
            Assert.AreEqual(49m, PricingCalculator.EquipmentCost(lines));
        }

        [Test]
        public void The_discount_applies_to_the_room_but_not_to_equipment()
        {
            Assert.AreEqual(235.30m, PricingCalculator.Total(207m, 49m, "Patron"));
        }

        [Test]
        public void Totals_round_half_up_to_pence()
        {
            Assert.AreEqual(25.88m, PricingCalculator.Total(25.875m, 0m, "Standard"));
        }
    }
}
