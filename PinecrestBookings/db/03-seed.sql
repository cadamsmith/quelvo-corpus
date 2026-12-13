-- Pinecrest Bookings: seed data. Every person, room and booking here is invented.
--
-- Sign-in accounts for a local copy. All three share the password "pinecrest-local", which exists
-- only in this seed script. The hash is SHA-256 over salt + password, written as lowercase hex,
-- the same way PasswordHasher does it.
DECLARE @Password varchar(40) = 'pinecrest-local';

INSERT INTO dbo.AppUser (UserName, DisplayName, PasswordSalt, PasswordHash, Role, IsLocked, FailedSignIns, LastSignInOn)
SELECT u.UserName, u.DisplayName, u.Salt,
       LOWER(CONVERT(varchar(64), HASHBYTES('SHA2_256', u.Salt + @Password), 2)),
       u.Role, 0, 0, NULL
FROM (VALUES
    ('frontdesk', 'Front Desk',     'a1f3c5e7b9d2468f', 'Staff'),
    ('manager',   'Centre Manager', '0b2d4f6a8c1e3579', 'Manager'),
    ('admin',     'Administrator',  '9e7c5a3b1d0f2468', 'Admin')
) AS u (UserName, DisplayName, Salt, Role);

INSERT INTO dbo.Member (FullName, Email, Phone, MembershipType, JoinedOn, IsActive) VALUES
('Member One',   'member.one@pinecrest.example',   '555-0101', 'Standard',   '2019-04-02', 1),
('Member Two',   'member.two@pinecrest.example',   NULL,       'Concession', '2020-09-15', 1),
('Member Three', 'member.three@pinecrest.example', '555-0103', 'Patron',     '2018-01-20', 1),
('Member Four',  'member.four@pinecrest.example',  '555-0104', 'Standard',   '2021-06-30', 0);

INSERT INTO dbo.Room (Name, Capacity, HourlyRate, HasProjector, IsActive) VALUES
('Main Hall',     120, 60.00, 1, 1),
('Garden Room',    30, 28.00, 0, 1),
('Workshop',       16, 22.50, 0, 1),
('Meeting Room A',  8, 15.00, 1, 1),
('Old Annexe',     20, 18.00, 0, 0);

INSERT INTO dbo.EquipmentItem (Name, DailyRate, QuantityOwned) VALUES
('Portable PA system', 25.00, 2),
('Folding tables (set of 10)', 12.00, 4),
('Flip chart', 4.00, 6);

INSERT INTO dbo.Booking (RoomId, MemberId, Title, StartsAt, EndsAt, Attendees, Status, Cost, CreatedBy, CreatedOn, Notes) VALUES
(1, 3, 'Quiz night',          '2030-03-08T19:00:00', '2030-03-08T22:00:00', 90, 'Confirmed', 235.30, 'frontdesk', '2030-02-01T10:12:00', NULL),
(2, 1, 'Book group',          '2030-03-06T10:00:00', '2030-03-06T12:00:00', 12, 'Confirmed',  56.00, 'frontdesk', '2030-02-03T09:40:00', NULL),
(3, 2, 'Woodwork for beginners', '2030-03-06T14:00:00', '2030-03-06T16:30:00', 10, 'Confirmed', 45.00, 'manager', '2030-02-04T15:05:00', 'Bring own safety glasses.'),
(4, 1, 'Committee meeting',   '2030-03-06T18:00:00', '2030-03-06T19:30:00',  7, 'Tentative',  25.88, 'frontdesk', '2030-02-10T11:00:00', NULL),
(2, 3, 'Cancelled recital',   '2030-03-09T15:00:00', '2030-03-09T17:00:00', 25, 'Cancelled',   0.00, 'manager',   '2030-02-11T16:20:00', 'Cancelled by the member.');

INSERT INTO dbo.BookingEquipment (BookingId, EquipmentItemId, Quantity) VALUES
(1, 1, 1),
(1, 2, 2);
