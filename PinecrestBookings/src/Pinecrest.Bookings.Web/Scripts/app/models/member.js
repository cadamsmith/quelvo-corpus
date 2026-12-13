// Needs util.js. Built from the PascalCase JSON that JavaScriptSerializer writes.
pinecrest.models.Member = function (data) {
    var self = this;
    self.MemberId = ko.observable(data.MemberId || 0);
    self.FullName = ko.observable(data.FullName || '');
    self.Email = ko.observable(data.Email || '');
    self.Phone = ko.observable(data.Phone || '');
    self.MembershipType = ko.observable(data.MembershipType || 'Standard');
    self.IsActive = ko.observable(data.IsActive !== false);
    self.UpcomingBookings = data.UpcomingBookings || 0;
    self.joinedText = pinecrest.util.day(pinecrest.util.parseDate(data.JoinedOn));
};
