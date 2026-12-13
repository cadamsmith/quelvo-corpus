-- Marlowe Fleet: seed data. Every depot, person, vehicle and part here is invented.
INSERT INTO dbo.Depot (Code, Name, IsActive) VALUES
('NTH', 'Northgate Depot', 1),
('RVS', 'Riverside Depot', 1),
('OLD', 'Old Mill Yard',   0);

INSERT INTO dbo.Technician (DepotId, UserName, FullName, Email, HourlyRate, IsActive) VALUES
(1, 'tech.one',   'Technician One',   'tech.one@marlowe.example',   42.00, 1),
(1, 'tech.two',   'Technician Two',   'tech.two@marlowe.example',   38.50, 1),
(2, 'tech.three', 'Technician Three', 'tech.three@marlowe.example', 44.25, 1),
(2, 'tech.four',  'Technician Four',  'tech.four@marlowe.example',  36.00, 0);

INSERT INTO dbo.Vehicle (DepotId, FleetNumber, Registration, Make, Model, VehicleType, YearBuilt, OdometerKm, Status, AcquiredOn, RetiredOn, Notes) VALUES
(1, 'MF-0101', 'ZZ01 AAA', 'Corvane', 'Hauler 7',   'RefuseTruck', 2016, 148200, 'InService', '2016-03-14', NULL, NULL),
(1, 'MF-0102', 'ZZ01 AAB', 'Corvane', 'Hauler 7',   'RefuseTruck', 2016, 151930, 'OffRoad',   '2016-03-14', NULL, 'Hydraulic leak, waiting on parts.'),
(1, 'MF-0210', 'ZZ02 ABC', 'Pellam',  'Citylight',  'Van',         2019,  62400, 'InService', '2019-07-01', NULL, NULL),
(2, 'MF-0211', 'ZZ02 ABD', 'Pellam',  'Citylight',  'Van',         2019,  58110, 'InService', '2019-07-01', NULL, NULL),
(2, 'MF-0305', 'ZZ03 ACE', 'Tarn',    'Sweep 400',  'Sweeper',     2021,  21750, 'InService', '2021-02-09', NULL, NULL),
(2, 'MF-0044', 'ZZ00 AAD', 'Corvane', 'Hauler 5',   'RefuseTruck', 2009, 402115, 'Retired',   '2009-05-20', '2022-11-30', 'Sold at auction.');

INSERT INTO dbo.Part (PartNumber, Description, UnitCost, QuantityOnHand, ReorderLevel, IsActive) VALUES
('HYD-HOSE-12', 'Hydraulic hose 12 mm',    28.40, 14, 6, 1),
('FLT-OIL-7',   'Oil filter, Hauler 7',    11.95,  3, 8, 1),
('BRK-PAD-CL',  'Brake pads, Citylight',   46.00, 10, 4, 1),
('BRM-MAIN-40', 'Main broom, Sweep 400',  132.00,  2, 2, 1),
('BLB-H7',      'Headlamp bulb H7',         4.20, 40, 10, 1),
('BLT-ALT-5',   'Alternator belt, Hauler 5', 19.75, 5, 2, 0);

INSERT INTO dbo.WorkOrder (VehicleId, TechnicianId, Reference, Title, Description, Priority, Status, OpenedOn, OpenedBy, DueOn, ClosedOn, ClosedBy, OdometerKm, LabourHours, TotalCost) VALUES
(2, 1,    'WO-2024-0001', 'Hydraulic leak at rear lift', 'Fluid pooling under the lift ram.', 'High',   'InProgress', '2024-01-08T08:15:00', 'super.one', '2024-01-12', NULL, NULL, 151930, 3.50, 203.80),
(1, 2,    'WO-2024-0002', 'Scheduled service',           NULL,                                'Normal', 'Closed',     '2024-01-09T09:00:00', 'super.one', '2024-01-16', '2024-01-15T15:40:00', 'tech.two', 148200, 2.00, 88.95),
(3, NULL, 'WO-2024-0003', 'Front brakes squeal',         'Reported by the driver.',           'Normal', 'Open',       '2024-01-10T11:30:00', 'super.two', '2024-01-24', NULL, NULL, NULL, 0.00, 0.00),
(5, 3,    'WO-2024-0004', 'Replace main broom',          NULL,                                'Low',    'OnHold',     '2024-01-11T14:05:00', 'super.two', NULL,         NULL, NULL, 21750, 0.50, 22.13);

INSERT INTO dbo.WorkOrderLine (WorkOrderId, PartId, Quantity, UnitCost, AddedOn, AddedBy) VALUES
(1, 1, 2, 28.40, '2024-01-08T10:00:00', 'tech.one'),
(2, 2, 1, 11.95, '2024-01-15T13:10:00', 'tech.two');

INSERT INTO dbo.Inspection (VehicleId, InspectionType, DueOn, CompletedOn, Result, InspectorName, Notes) VALUES
(1, 'Roadworthy', '2024-06-30', NULL,         NULL,   NULL,            NULL),
(2, 'Roadworthy', '2023-12-15', NULL,         NULL,   NULL,            NULL),
(3, 'Emissions',  '2024-02-01', NULL,         NULL,   NULL,            NULL),
(4, 'Roadworthy', '2023-09-30', '2023-09-22', 'Pass', 'Inspector One', NULL),
(5, 'LiftGear',   '2023-11-20', NULL,         NULL,   NULL,            'Booked twice, cancelled twice.');

INSERT INTO dbo.AuditEntry (EntityName, EntityId, Action, UserName, OccurredOn, Detail) VALUES
('WorkOrder', 1, 'Created', 'super.one', '2024-01-08T08:15:00', NULL),
('WorkOrder', 2, 'Closed',  'tech.two',  '2024-01-15T15:40:00', 'Closed with 2.00 labour hours');
