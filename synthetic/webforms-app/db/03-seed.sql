-- Larkspur Helpdesk: seed data. Every person, address and ticket here is invented.
--
-- Sign-in accounts for a local copy. Both share the password "larkspur-local", which exists only
-- in this seed script. The hash is SHA-256 over salt + password, written as lowercase hex, the
-- same way Security.HashPassword does it.
DECLARE @Password varchar(40) = 'larkspur-local';

INSERT INTO dbo.Staff (UserName, DisplayName, PasswordSalt, PasswordHash, Role, IsActive)
SELECT u.UserName, u.DisplayName, u.Salt, LOWER(CONVERT(varchar(64), HASHBYTES('SHA2_256', u.Salt + @Password), 2)), u.Role, 1
FROM (VALUES
    ('agent.one', 'Agent One', '3c9a1e7f5b2d8046', 'Agent'),
    ('agent.two', 'Agent Two', 'd41f8b6a0c3e7952', 'Agent'),
    ('lead.one',  'Lead One',  '7e2b9d4c1a6f0358', 'Lead')
) AS u (UserName, DisplayName, Salt, Role);

INSERT INTO dbo.Category (Name, IsActive) VALUES
('Hardware', 1), ('Software', 1), ('Accounts and access', 1), ('Network', 1), ('Telephones', 0);

INSERT INTO dbo.Ticket (Subject, Description, RequesterName, RequesterEmail, CategoryId, Priority, Status, AssignedStaffId, OpenedOn, DueOn, ClosedOn) VALUES
('Laptop will not charge',          'The charging light stays off with two different chargers.', 'Requester One',   'requester.one@larkspur.example',   1, 'High',   'Open',     1,    '2030-02-04T09:12:00', '2030-02-06T17:00:00', NULL),
('Cannot open the finance share',   'Access denied since Monday morning.',                        'Requester Two',   'requester.two@larkspur.example',   3, 'Normal', 'Waiting',  2,    '2030-02-04T10:40:00', '2030-02-08T17:00:00', NULL),
('Spreadsheet add-in missing',      'The reporting add-in vanished after the update.',            'Requester Three', 'requester.three@larkspur.example', 2, 'Low',    'New',      NULL, '2030-02-05T08:05:00', NULL,                  NULL),
('Meeting room screen flickers',    'Room 2, intermittent.',                                      'Requester One',   'requester.one@larkspur.example',   1, 'Low',    'Resolved', 1,    '2030-01-28T14:20:00', '2030-02-01T17:00:00', '2030-01-30T11:00:00'),
('New starter account',             'Starts on the 12th. Needs email and the HR system.',         'Requester Four',  'requester.four@larkspur.example',  3, 'Normal', 'Closed',   3,    '2030-01-20T09:00:00', '2030-01-24T17:00:00', '2030-01-22T16:30:00'),
('Wi-Fi drops on the second floor', 'Several people affected near the east stairs.',              'Requester Five',  'requester.five@larkspur.example',  4, 'High',   'New',      NULL, '2030-02-05T11:47:00', '2030-02-05T17:00:00', NULL);

INSERT INTO dbo.TicketComment (TicketId, StaffId, Body, IsInternal, CreatedOn) VALUES
(1000, 1, 'Collected the laptop. Testing with a bench charger.',     0, '2030-02-04T11:00:00'),
(1000, 1, 'Charging port looks damaged. Ordering a replacement.',    1, '2030-02-04T15:30:00'),
(1001, 2, 'Asked the requester''s manager to confirm the access.',   0, '2030-02-04T13:15:00'),
(1003, 1, 'Replaced the cable. No flicker in an hour of testing.',   0, '2030-01-30T10:55:00');
