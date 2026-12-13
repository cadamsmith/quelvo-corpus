-- Harborline Rates: schema. Synthetic sample data model, invented for the quelvo-corpus repository.
-- Run against an empty database named HarborlineRates on SQL Server 2016 or later (the procedures use FOR JSON).

CREATE TABLE dbo.Port (
    PortCode      char(5)        NOT NULL CONSTRAINT PK_Port PRIMARY KEY,
    PortName      nvarchar(80)   NOT NULL,
    CountryCode   char(2)        NOT NULL,
    Region        varchar(20)    NOT NULL,
    IsActive      bit            NOT NULL CONSTRAINT DF_Port_IsActive DEFAULT (1)
);

CREATE TABLE dbo.ContainerType (
    ContainerCode varchar(6)     NOT NULL CONSTRAINT PK_ContainerType PRIMARY KEY,
    Description   nvarchar(60)   NOT NULL,
    LengthFeet    int            NOT NULL,
    IsRefrigerated bit           NOT NULL
);

CREATE TABLE dbo.Tariff (
    TariffId        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tariff PRIMARY KEY,
    OriginPort      char(5)        NOT NULL CONSTRAINT FK_Tariff_Origin REFERENCES dbo.Port (PortCode),
    DestinationPort char(5)        NOT NULL CONSTRAINT FK_Tariff_Destination REFERENCES dbo.Port (PortCode),
    ContainerCode   varchar(6)     NOT NULL CONSTRAINT FK_Tariff_Container REFERENCES dbo.ContainerType (ContainerCode),
    BaseRate        decimal(12, 2) NOT NULL,
    CurrencyCode    char(3)        NOT NULL,
    TransitDays     int            NOT NULL,
    EffectiveFrom   date           NOT NULL,
    EffectiveTo     date           NULL
);

CREATE INDEX IX_Tariff_Lane ON dbo.Tariff (OriginPort, DestinationPort, EffectiveFrom);

CREATE TABLE dbo.Surcharge (
    SurchargeId   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Surcharge PRIMARY KEY,
    PortCode      char(5)        NOT NULL CONSTRAINT FK_Surcharge_Port REFERENCES dbo.Port (PortCode),
    SurchargeCode varchar(10)    NOT NULL,
    Description   nvarchar(120)  NOT NULL,
    Amount        decimal(12, 2) NOT NULL,
    CurrencyCode  char(3)        NOT NULL,
    IsPercentage  bit            NOT NULL,
    EffectiveFrom date           NOT NULL,
    EffectiveTo   date           NULL
);

CREATE TABLE dbo.Sailing (
    SailingId       int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sailing PRIMARY KEY,
    VesselName      nvarchar(60)   NOT NULL,
    VoyageNumber    varchar(12)    NOT NULL,
    OriginPort      char(5)        NOT NULL CONSTRAINT FK_Sailing_Origin REFERENCES dbo.Port (PortCode),
    DestinationPort char(5)        NOT NULL CONSTRAINT FK_Sailing_Destination REFERENCES dbo.Port (PortCode),
    DepartsOn       datetime       NOT NULL,
    ArrivesOn       datetime       NOT NULL,
    CutoffOn        datetime       NOT NULL
);

CREATE TABLE dbo.ClientDiscount (
    ClientCode      varchar(12)   NOT NULL,
    Region          varchar(20)   NOT NULL,
    DiscountPercent decimal(5, 2) NOT NULL,
    CONSTRAINT PK_ClientDiscount PRIMARY KEY (ClientCode, Region)
);
