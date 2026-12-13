-- FenwickVisitors: tables for the VisitorsModel model. Generated from the model by stamp.py; no seed data.
SET NOCOUNT ON;
GO

CREATE TABLE dbo.Site (
    SiteId INT IDENTITY(1,1) NOT NULL,
    Code VARCHAR(8) NOT NULL,
    Name NVARCHAR(80) NOT NULL,
    Address NVARCHAR(200) NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Site PRIMARY KEY (SiteId)
);
GO

CREATE TABLE dbo.Host (
    HostId INT IDENTITY(1,1) NOT NULL,
    SiteId INT NOT NULL,
    FullName NVARCHAR(80) NOT NULL,
    Email VARCHAR(120) NOT NULL,
    Phone VARCHAR(30) NULL,
    Department NVARCHAR(60) NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Host PRIMARY KEY (HostId)
);
GO

CREATE TABLE dbo.Visitor (
    VisitorId INT IDENTITY(1,1) NOT NULL,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Company NVARCHAR(100) NULL,
    Email VARCHAR(120) NULL,
    Phone VARCHAR(30) NULL,
    CreatedOn DATETIME NOT NULL,
    CONSTRAINT PK_Visitor PRIMARY KEY (VisitorId)
);
GO

CREATE TABLE dbo.Badge (
    BadgeId INT IDENTITY(1,1) NOT NULL,
    SiteId INT NOT NULL,
    BadgeNumber VARCHAR(12) NOT NULL,
    BadgeType VARCHAR(20) NOT NULL,
    IsIssued BIT NOT NULL,
    CONSTRAINT PK_Badge PRIMARY KEY (BadgeId)
);
GO

CREATE TABLE dbo.Visit (
    VisitId INT IDENTITY(1,1) NOT NULL,
    VisitorId INT NOT NULL,
    HostId INT NOT NULL,
    SiteId INT NOT NULL,
    BadgeId INT NULL,
    Purpose NVARCHAR(200) NOT NULL,
    ExpectedOn DATETIME NOT NULL,
    SignedInOn DATETIME NULL,
    SignedOutOn DATETIME NULL,
    VehicleRegistration VARCHAR(12) NULL,
    Notes NVARCHAR(MAX) NULL,
    CONSTRAINT PK_Visit PRIMARY KEY (VisitId)
);
GO

ALTER TABLE dbo.Host ADD CONSTRAINT FK_Host_Site FOREIGN KEY (SiteId) REFERENCES dbo.Site (SiteId);
ALTER TABLE dbo.Badge ADD CONSTRAINT FK_Badge_Site FOREIGN KEY (SiteId) REFERENCES dbo.Site (SiteId);
ALTER TABLE dbo.Visit ADD CONSTRAINT FK_Visit_Visitor FOREIGN KEY (VisitorId) REFERENCES dbo.Visitor (VisitorId);
ALTER TABLE dbo.Visit ADD CONSTRAINT FK_Visit_Host FOREIGN KEY (HostId) REFERENCES dbo.Host (HostId);
ALTER TABLE dbo.Visit ADD CONSTRAINT FK_Visit_Site FOREIGN KEY (SiteId) REFERENCES dbo.Site (SiteId);
ALTER TABLE dbo.Visit ADD CONSTRAINT FK_Visit_Badge FOREIGN KEY (BadgeId) REFERENCES dbo.Badge (BadgeId);
GO
