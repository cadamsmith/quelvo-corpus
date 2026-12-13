using System;
using System.Collections.Generic;
using NUnit.Framework;
using Pinecrest.Bookings.Web.Services;

namespace Pinecrest.Bookings.Tests
{
    [TestFixture]
    public class SlotCalculatorTests
    {
        private static readonly DateTime Day = new DateTime(2030, 3, 6);

        [Test]
        public void Ranges_that_share_time_overlap()
        {
            Assert.IsTrue(SlotCalculator.Overlaps(Day.AddHours(10), Day.AddHours(12), Day.AddHours(11), Day.AddHours(13)));
        }

        [Test]
        public void Ranges_that_only_touch_do_not_overlap()
        {
            Assert.IsFalse(SlotCalculator.Overlaps(Day.AddHours(10), Day.AddHours(12), Day.AddHours(12), Day.AddHours(13)));
        }

        [Test]
        public void Rounds_down_to_the_slot()
        {
            Assert.AreEqual(Day.AddHours(10.5), SlotCalculator.RoundDownToSlot(Day.AddHours(10).AddMinutes(47).AddSeconds(12), 30));
        }

        [Test]
        public void Slot_boundaries()
        {
            Assert.IsTrue(SlotCalculator.IsOnSlotBoundary(Day.AddHours(9.5), 30));
            Assert.IsFalse(SlotCalculator.IsOnSlotBoundary(Day.AddHours(9).AddMinutes(45), 30));
        }

        [Test]
        public void Free_ranges_are_the_gaps_between_bookings()
        {
            var booked = new List<Tuple<DateTime, DateTime>>
            {
                Tuple.Create(Day.AddHours(14), Day.AddHours(16.5)),
                Tuple.Create(Day.AddHours(10), Day.AddHours(12))
            };

            var free = SlotCalculator.FreeRanges(Day, 8, 22, booked);

            Assert.AreEqual(3, free.Count);
            Assert.AreEqual(Tuple.Create(Day.AddHours(8), Day.AddHours(10)), free[0]);
            Assert.AreEqual(Tuple.Create(Day.AddHours(12), Day.AddHours(14)), free[1]);
            Assert.AreEqual(Tuple.Create(Day.AddHours(16.5), Day.AddHours(22)), free[2]);
        }

        [Test]
        public void An_empty_day_is_free_from_opening_to_closing()
        {
            var free = SlotCalculator.FreeRanges(Day, 8, 22, new List<Tuple<DateTime, DateTime>>());
            Assert.AreEqual(1, free.Count);
            Assert.AreEqual(Tuple.Create(Day.AddHours(8), Day.AddHours(22)), free[0]);
        }

        [Test]
        public void A_booking_for_the_whole_day_leaves_nothing_free()
        {
            var booked = new List<Tuple<DateTime, DateTime>> { Tuple.Create(Day.AddHours(8), Day.AddHours(22)) };
            Assert.AreEqual(0, SlotCalculator.FreeRanges(Day, 8, 22, booked).Count);
        }
    }
}
