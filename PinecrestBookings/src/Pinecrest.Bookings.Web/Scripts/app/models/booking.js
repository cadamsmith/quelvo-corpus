// Needs util.js and api.js. Built from the camelCase JSON that Json.NET writes.
pinecrest.models.Booking = function (data) {
    var self = this;
    self.bookingId = data.bookingId;
    self.roomId = data.roomId;
    self.title = data.title;
    self.memberName = data.memberName;
    self.startsAt = pinecrest.util.parseDate(data.startsAt);
    self.endsAt = pinecrest.util.parseDate(data.endsAt);
    self.status = ko.observable(data.status);
    self.cost = ko.observable(data.cost);
    self.canCancel = ko.observable(data.canCancel);

    self.timeRange = pinecrest.util.time(self.startsAt) + ' to ' + pinecrest.util.time(self.endsAt);
    self.costText = ko.computed(function () { return pinecrest.util.money(self.cost()); });
    self.statusClass = ko.computed(function () { return 'booking booking-' + self.status().toLowerCase(); });
    self.editUrl = pinecrest.api.url('Bookings/Edit/' + self.bookingId);
};
