// Needs models/booking.js.
pinecrest.pages.calendar = (function () {
    function ViewModel(page) {
        var self = this;
        self.day = pinecrest.util.parseDate(page.day);
        self.canBook = page.canBook;
        self.rooms = page.rooms;
        self.bookings = ko.observableArray($.map(page.bookings, function (b) { return new pinecrest.models.Booking(b); }));

        self.bookingsFor = function (roomId) {
            return ko.utils.arrayFilter(self.bookings(), function (b) { return b.roomId === roomId; });
        };

        self.reload = function () {
            pinecrest.api.get('Bookings/Day', { date: pinecrest.util.isoDay(self.day) }).done(function (result) {
                self.bookings($.map(result.bookings, function (b) { return new pinecrest.models.Booking(b); }));
            });
        };

        self.confirm = function (booking) {
            pinecrest.api.post('Bookings/Confirm', { id: booking.bookingId }).done(self.reload);
        };

        self.cancel = function (booking) {
            var reason = window.prompt('Why is "' + booking.title + '" being cancelled?');
            if (!reason) { return; }
            pinecrest.api.post('Bookings/Cancel', { id: booking.bookingId, reason: reason }).done(self.reload);
        };
    }

    return {
        init: function (page) {
            ko.applyBindings(new ViewModel(page), document.getElementById('calendar'));
        }
    };
})();
