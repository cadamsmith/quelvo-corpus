-- FenwickPermits: tables for the PermitsModel model. Generated from the model by stamp.py; no seed data.
SET NOCOUNT ON;
GO

CREATE TABLE dbo.PermitType (
    PermitTypeId INT IDENTITY(1,1) NOT NULL,
    Code VARCHAR(10) NOT NULL,
    Name NVARCHAR(80) NOT NULL,
    BaseFee DECIMAL(10, 2) NOT NULL,
    InspectionsRequired INT NOT NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_PermitType PRIMARY KEY (PermitTypeId)
);
GO

CREATE TABLE dbo.Applicant (
    ApplicantId INT IDENTITY(1,1) NOT NULL,
    FullName NVARCHAR(100) NOT NULL,
    Organisation NVARCHAR(120) NULL,
    Email VARCHAR(120) NOT NULL,
    Phone VARCHAR(30) NULL,
    AddressLine NVARCHAR(200) NULL,
    CreatedOn DATETIME NOT NULL,
    CONSTRAINT PK_Applicant PRIMARY KEY (ApplicantId)
);
GO

CREATE TABLE dbo.Parcel (
    ParcelId INT IDENTITY(1,1) NOT NULL,
    Reference VARCHAR(20) NOT NULL,
    AddressLine NVARCHAR(200) NOT NULL,
    WardCode VARCHAR(8) NOT NULL,
    AreaSqm DECIMAL(12, 2) NULL,
    CONSTRAINT PK_Parcel PRIMARY KEY (ParcelId)
);
GO

CREATE TABLE dbo.Permit (
    PermitId INT IDENTITY(1,1) NOT NULL,
    PermitNumber VARCHAR(20) NULL,
    PermitTypeId INT NOT NULL,
    ApplicantId INT NOT NULL,
    ParcelId INT NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    Status VARCHAR(16) NOT NULL,
    SubmittedOn DATETIME NULL,
    DecidedOn DATETIME NULL,
    DecidedBy VARCHAR(40) NULL,
    ValidUntil DATE NULL,
    CONSTRAINT PK_Permit PRIMARY KEY (PermitId)
);
GO

CREATE TABLE dbo.Inspection (
    InspectionId INT IDENTITY(1,1) NOT NULL,
    PermitId INT NOT NULL,
    ScheduledFor DATETIME NOT NULL,
    InspectorUserName VARCHAR(40) NULL,
    Outcome VARCHAR(16) NULL,
    CompletedOn DATETIME NULL,
    Notes NVARCHAR(MAX) NULL,
    CONSTRAINT PK_Inspection PRIMARY KEY (InspectionId)
);
GO

CREATE TABLE dbo.Fee (
    FeeId INT IDENTITY(1,1) NOT NULL,
    PermitId INT NOT NULL,
    FeeCode VARCHAR(10) NOT NULL,
    Amount DECIMAL(10, 2) NOT NULL,
    RaisedOn DATETIME NOT NULL,
    IsWaived BIT NOT NULL,
    CONSTRAINT PK_Fee PRIMARY KEY (FeeId)
);
GO

CREATE TABLE dbo.Payment (
    PaymentId INT IDENTITY(1,1) NOT NULL,
    FeeId INT NOT NULL,
    Amount DECIMAL(10, 2) NOT NULL,
    PaidOn DATETIME NOT NULL,
    Method VARCHAR(16) NOT NULL,
    Reference VARCHAR(40) NULL,
    CONSTRAINT PK_Payment PRIMARY KEY (PaymentId)
);
GO

CREATE TABLE dbo.PermitNote (
    PermitNoteId INT IDENTITY(1,1) NOT NULL,
    PermitId INT NOT NULL,
    Body NVARCHAR(MAX) NOT NULL,
    CreatedBy VARCHAR(40) NOT NULL,
    CreatedOn DATETIME NOT NULL,
    CONSTRAINT PK_PermitNote PRIMARY KEY (PermitNoteId)
);
GO

CREATE TABLE dbo.AuditEntry (
    AuditEntryId INT IDENTITY(1,1) NOT NULL,
    EntityName VARCHAR(40) NOT NULL,
    EntityId INT NOT NULL,
    Action VARCHAR(20) NOT NULL,
    UserName VARCHAR(40) NOT NULL,
    OccurredOn DATETIME NOT NULL,
    Detail NVARCHAR(MAX) NULL,
    CONSTRAINT PK_AuditEntry PRIMARY KEY (AuditEntryId)
);
GO

ALTER TABLE dbo.Permit ADD CONSTRAINT FK_Permit_PermitType FOREIGN KEY (PermitTypeId) REFERENCES dbo.PermitType (PermitTypeId);
ALTER TABLE dbo.Permit ADD CONSTRAINT FK_Permit_Applicant FOREIGN KEY (ApplicantId) REFERENCES dbo.Applicant (ApplicantId);
ALTER TABLE dbo.Permit ADD CONSTRAINT FK_Permit_Parcel FOREIGN KEY (ParcelId) REFERENCES dbo.Parcel (ParcelId);
ALTER TABLE dbo.Inspection ADD CONSTRAINT FK_Inspection_Permit FOREIGN KEY (PermitId) REFERENCES dbo.Permit (PermitId);
ALTER TABLE dbo.Fee ADD CONSTRAINT FK_Fee_Permit FOREIGN KEY (PermitId) REFERENCES dbo.Permit (PermitId);
ALTER TABLE dbo.Payment ADD CONSTRAINT FK_Payment_Fee FOREIGN KEY (FeeId) REFERENCES dbo.Fee (FeeId);
ALTER TABLE dbo.PermitNote ADD CONSTRAINT FK_PermitNote_Permit FOREIGN KEY (PermitId) REFERENCES dbo.Permit (PermitId);
GO

CREATE SEQUENCE dbo.PermitNumberSequence AS INT START WITH 1 INCREMENT BY 1;
GO
