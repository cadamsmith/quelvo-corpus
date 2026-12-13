-- FenwickTraining: tables for the TrainingModel model. Generated from the model by stamp.py; no seed data.
SET NOCOUNT ON;
GO

CREATE TABLE dbo.Department (
    DepartmentId INT IDENTITY(1,1) NOT NULL,
    Code VARCHAR(10) NOT NULL,
    Name NVARCHAR(80) NOT NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Department PRIMARY KEY (DepartmentId)
);
GO

CREATE TABLE dbo.Trainer (
    TrainerId INT IDENTITY(1,1) NOT NULL,
    FullName NVARCHAR(80) NOT NULL,
    Email VARCHAR(120) NOT NULL,
    IsExternal BIT NOT NULL,
    Company NVARCHAR(100) NULL,
    CONSTRAINT PK_Trainer PRIMARY KEY (TrainerId)
);
GO

CREATE TABLE dbo.Course (
    CourseId INT IDENTITY(1,1) NOT NULL,
    DepartmentId INT NULL,
    Code VARCHAR(12) NOT NULL,
    Title NVARCHAR(120) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    DurationHours DECIMAL(5, 2) NOT NULL,
    ValidForMonths INT NULL,
    IsMandatory BIT NOT NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Course PRIMARY KEY (CourseId)
);
GO

CREATE TABLE dbo.CourseSession (
    CourseSessionId INT IDENTITY(1,1) NOT NULL,
    CourseId INT NOT NULL,
    TrainerId INT NULL,
    StartsOn DATETIME NOT NULL,
    EndsOn DATETIME NOT NULL,
    Location NVARCHAR(80) NOT NULL,
    Capacity INT NOT NULL,
    Status VARCHAR(16) NOT NULL,
    CONSTRAINT PK_CourseSession PRIMARY KEY (CourseSessionId)
);
GO

CREATE TABLE dbo.Employee (
    EmployeeId INT IDENTITY(1,1) NOT NULL,
    DepartmentId INT NOT NULL,
    EmployeeNumber VARCHAR(10) NOT NULL,
    FullName NVARCHAR(80) NOT NULL,
    Email VARCHAR(120) NOT NULL,
    JobTitle NVARCHAR(80) NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Employee PRIMARY KEY (EmployeeId)
);
GO

CREATE TABLE dbo.Enrollment (
    EnrollmentId INT IDENTITY(1,1) NOT NULL,
    CourseSessionId INT NOT NULL,
    EmployeeId INT NOT NULL,
    EnrolledOn DATETIME NOT NULL,
    Status VARCHAR(16) NOT NULL,
    Score DECIMAL(5, 2) NULL,
    CompletedOn DATETIME NULL,
    CONSTRAINT PK_Enrollment PRIMARY KEY (EnrollmentId)
);
GO

CREATE TABLE dbo.Certification (
    CertificationId INT IDENTITY(1,1) NOT NULL,
    EmployeeId INT NOT NULL,
    CourseId INT NOT NULL,
    IssuedOn DATE NOT NULL,
    ExpiresOn DATE NULL,
    CertificateNumber VARCHAR(20) NOT NULL,
    CONSTRAINT PK_Certification PRIMARY KEY (CertificationId)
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

ALTER TABLE dbo.Course ADD CONSTRAINT FK_Course_Department FOREIGN KEY (DepartmentId) REFERENCES dbo.Department (DepartmentId);
ALTER TABLE dbo.CourseSession ADD CONSTRAINT FK_CourseSession_Course FOREIGN KEY (CourseId) REFERENCES dbo.Course (CourseId);
ALTER TABLE dbo.CourseSession ADD CONSTRAINT FK_CourseSession_Trainer FOREIGN KEY (TrainerId) REFERENCES dbo.Trainer (TrainerId);
ALTER TABLE dbo.Employee ADD CONSTRAINT FK_Employee_Department FOREIGN KEY (DepartmentId) REFERENCES dbo.Department (DepartmentId);
ALTER TABLE dbo.Enrollment ADD CONSTRAINT FK_Enrollment_CourseSession FOREIGN KEY (CourseSessionId) REFERENCES dbo.CourseSession (CourseSessionId);
ALTER TABLE dbo.Enrollment ADD CONSTRAINT FK_Enrollment_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employee (EmployeeId);
ALTER TABLE dbo.Certification ADD CONSTRAINT FK_Certification_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employee (EmployeeId);
ALTER TABLE dbo.Certification ADD CONSTRAINT FK_Certification_Course FOREIGN KEY (CourseId) REFERENCES dbo.Course (CourseId);
GO
