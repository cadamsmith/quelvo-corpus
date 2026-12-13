-- Harborline Rates: seed data. Every port, vessel, client and price here is invented.
INSERT INTO dbo.Port (PortCode, PortName, CountryCode, Region, IsActive) VALUES
('XAHVN', 'Aldhaven',      'XA', 'NORTH', 1),
('XABRK', 'Brackwater',    'XA', 'NORTH', 1),
('XBCRL', 'Corliss Point', 'XB', 'SOUTH', 1),
('XBDUN', 'Dunmere',       'XB', 'SOUTH', 1),
('XCELM', 'Elmstrand',     'XC', 'EAST',  1),
('XCFNR', 'Fenner Quay',   'XC', 'EAST',  0);

INSERT INTO dbo.ContainerType (ContainerCode, Description, LengthFeet, IsRefrigerated) VALUES
('20GP', '20 ft general purpose', 20, 0),
('40GP', '40 ft general purpose', 40, 0),
('40HC', '40 ft high cube',       40, 0),
('40RF', '40 ft refrigerated',    40, 1);

INSERT INTO dbo.Tariff (OriginPort, DestinationPort, ContainerCode, BaseRate, CurrencyCode, TransitDays, EffectiveFrom, EffectiveTo) VALUES
('XAHVN', 'XBCRL', '20GP',  840.00, 'XTS', 6, '2020-01-01', NULL),
('XAHVN', 'XBCRL', '40GP', 1410.00, 'XTS', 6, '2020-01-01', NULL),
('XAHVN', 'XBCRL', '40HC', 1495.00, 'XTS', 6, '2020-01-01', NULL),
('XAHVN', 'XBCRL', '40RF', 2630.00, 'XTS', 6, '2020-01-01', NULL),
('XAHVN', 'XCELM', '20GP', 1120.00, 'XTS', 9, '2020-01-01', '2021-12-31'),
('XAHVN', 'XCELM', '20GP', 1185.00, 'XTS', 9, '2022-01-01', NULL),
('XAHVN', 'XCELM', '40GP', 1930.00, 'XTS', 9, '2022-01-01', NULL),
('XABRK', 'XBDUN', '20GP',  705.00, 'XTS', 4, '2020-01-01', NULL),
('XABRK', 'XBDUN', '40GP', 1240.00, 'XTS', 4, '2020-01-01', NULL),
('XBCRL', 'XCELM', '40HC', 1675.00, 'XTS', 7, '2021-06-01', NULL),
('XBDUN', 'XAHVN', '20GP',  910.00, 'XTS', 5, '2020-01-01', NULL),
('XCELM', 'XAHVN', '40RF', 2890.00, 'XTS', 9, '2020-01-01', NULL);

INSERT INTO dbo.Surcharge (PortCode, SurchargeCode, Description, Amount, CurrencyCode, IsPercentage, EffectiveFrom, EffectiveTo) VALUES
('XAHVN', 'THC',  'Terminal handling',        95.00, 'XTS', 0, '2020-01-01', NULL),
('XAHVN', 'DOC',  'Documentation',            35.00, 'XTS', 0, '2020-01-01', NULL),
('XBCRL', 'THC',  'Terminal handling',       110.00, 'XTS', 0, '2020-01-01', NULL),
('XBCRL', 'CONG', 'Congestion',                4.50, 'XTS', 1, '2022-03-01', NULL),
('XCELM', 'THC',  'Terminal handling',       120.00, 'XTS', 0, '2020-01-01', NULL),
('XCELM', 'ICE',  'Winter ice class',          6.00, 'XTS', 1, '2020-11-01', '2021-03-31'),
('XBDUN', 'THC',  'Terminal handling',        88.00, 'XTS', 0, '2020-01-01', NULL);

INSERT INTO dbo.Sailing (VesselName, VoyageNumber, OriginPort, DestinationPort, DepartsOn, ArrivesOn, CutoffOn) VALUES
('Marrow Tern',   'MT2401', 'XAHVN', 'XBCRL', '2030-01-06T18:00:00', '2030-01-12T06:00:00', '2030-01-04T12:00:00'),
('Marrow Tern',   'MT2402', 'XAHVN', 'XBCRL', '2030-01-20T18:00:00', '2030-01-26T06:00:00', '2030-01-18T12:00:00'),
('Saltmarsh Wren','SW1107', 'XAHVN', 'XCELM', '2030-01-09T09:30:00', '2030-01-18T15:00:00', '2030-01-07T12:00:00'),
('Grey Petrel',   'GP0312', 'XABRK', 'XBDUN', '2030-01-11T22:00:00', '2030-01-15T08:00:00', '2030-01-10T12:00:00'),
('Grey Petrel',   'GP0313', 'XBDUN', 'XAHVN', '2030-01-17T22:00:00', '2030-01-22T08:00:00', '2030-01-16T12:00:00');

INSERT INTO dbo.ClientDiscount (ClientCode, Region, DiscountPercent) VALUES
('OSTLER', 'NORTH', 5.00),
('OSTLER', 'SOUTH', 3.50),
('PELHAM', 'EAST',  7.25);
