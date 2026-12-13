-- FenwickReference: tables for the ReferenceModel model. Generated from the model by stamp.py; no seed data.
SET NOCOUNT ON;
GO

CREATE TABLE dbo.Ward (
    WardId INT IDENTITY(1,1) NOT NULL,
    Code VARCHAR(8) NOT NULL,
    Name NVARCHAR(80) NOT NULL,
    CONSTRAINT PK_Ward PRIMARY KEY (WardId)
);
GO

CREATE TABLE dbo.Street (
    StreetId INT IDENTITY(1,1) NOT NULL,
    WardId INT NOT NULL,
    Name NVARCHAR(120) NOT NULL,
    Locality NVARCHAR(80) NULL,
    CONSTRAINT PK_Street PRIMARY KEY (StreetId)
);
GO

CREATE TABLE dbo.FeeSchedule (
    FeeScheduleId INT IDENTITY(1,1) NOT NULL,
    FeeCode VARCHAR(10) NOT NULL,
    Description NVARCHAR(120) NOT NULL,
    Amount DECIMAL(10, 2) NOT NULL,
    EffectiveFrom DATE NOT NULL,
    EffectiveTo DATE NULL,
    CONSTRAINT PK_FeeSchedule PRIMARY KEY (FeeScheduleId)
);
GO

ALTER TABLE dbo.Street ADD CONSTRAINT FK_Street_Ward FOREIGN KEY (WardId) REFERENCES dbo.Ward (WardId);
GO
