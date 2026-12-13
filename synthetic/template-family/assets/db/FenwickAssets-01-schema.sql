-- FenwickAssets: tables for the AssetsModel model. Generated from the model by stamp.py; no seed data.
SET NOCOUNT ON;
GO

CREATE TABLE dbo.Location (
    LocationId INT IDENTITY(1,1) NOT NULL,
    Code VARCHAR(10) NOT NULL,
    Name NVARCHAR(80) NOT NULL,
    Building NVARCHAR(80) NULL,
    Floor VARCHAR(8) NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Location PRIMARY KEY (LocationId)
);
GO

CREATE TABLE dbo.AssetCategory (
    AssetCategoryId INT IDENTITY(1,1) NOT NULL,
    Name NVARCHAR(60) NOT NULL,
    UsefulLifeYears INT NOT NULL,
    DepreciationMethod VARCHAR(16) NOT NULL,
    CONSTRAINT PK_AssetCategory PRIMARY KEY (AssetCategoryId)
);
GO

CREATE TABLE dbo.Supplier (
    SupplierId INT IDENTITY(1,1) NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    ContactEmail VARCHAR(120) NULL,
    Phone VARCHAR(30) NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Supplier PRIMARY KEY (SupplierId)
);
GO

CREATE TABLE dbo.Employee (
    EmployeeId INT IDENTITY(1,1) NOT NULL,
    EmployeeNumber VARCHAR(10) NOT NULL,
    FullName NVARCHAR(80) NOT NULL,
    Email VARCHAR(120) NOT NULL,
    IsActive BIT NOT NULL,
    CONSTRAINT PK_Employee PRIMARY KEY (EmployeeId)
);
GO

CREATE TABLE dbo.Asset (
    AssetId INT IDENTITY(1,1) NOT NULL,
    AssetTag VARCHAR(16) NOT NULL,
    AssetCategoryId INT NOT NULL,
    LocationId INT NOT NULL,
    SupplierId INT NULL,
    Description NVARCHAR(200) NOT NULL,
    SerialNumber VARCHAR(40) NULL,
    PurchasedOn DATE NOT NULL,
    PurchaseCost DECIMAL(12, 2) NOT NULL,
    Status VARCHAR(16) NOT NULL,
    NextMaintenanceOn DATE NULL,
    CONSTRAINT PK_Asset PRIMARY KEY (AssetId)
);
GO

CREATE TABLE dbo.Assignment (
    AssignmentId INT IDENTITY(1,1) NOT NULL,
    AssetId INT NOT NULL,
    EmployeeId INT NOT NULL,
    AssignedOn DATETIME NOT NULL,
    ReturnedOn DATETIME NULL,
    Notes NVARCHAR(MAX) NULL,
    CONSTRAINT PK_Assignment PRIMARY KEY (AssignmentId)
);
GO

CREATE TABLE dbo.MaintenanceRecord (
    MaintenanceRecordId INT IDENTITY(1,1) NOT NULL,
    AssetId INT NOT NULL,
    SupplierId INT NULL,
    PerformedOn DATE NOT NULL,
    Description NVARCHAR(400) NOT NULL,
    Cost DECIMAL(10, 2) NOT NULL,
    PerformedBy NVARCHAR(80) NOT NULL,
    CONSTRAINT PK_MaintenanceRecord PRIMARY KEY (MaintenanceRecordId)
);
GO

CREATE TABLE dbo.PurchaseOrder (
    PurchaseOrderId INT IDENTITY(1,1) NOT NULL,
    OrderNumber VARCHAR(16) NOT NULL,
    SupplierId INT NOT NULL,
    OrderedOn DATE NOT NULL,
    Status VARCHAR(16) NOT NULL,
    Total DECIMAL(12, 2) NOT NULL,
    CONSTRAINT PK_PurchaseOrder PRIMARY KEY (PurchaseOrderId)
);
GO

CREATE TABLE dbo.PurchaseOrderLine (
    PurchaseOrderLineId INT IDENTITY(1,1) NOT NULL,
    PurchaseOrderId INT NOT NULL,
    AssetCategoryId INT NOT NULL,
    Description NVARCHAR(200) NOT NULL,
    Quantity INT NOT NULL,
    UnitCost DECIMAL(12, 2) NOT NULL,
    CONSTRAINT PK_PurchaseOrderLine PRIMARY KEY (PurchaseOrderLineId)
);
GO

CREATE TABLE dbo.Disposal (
    DisposalId INT IDENTITY(1,1) NOT NULL,
    AssetId INT NOT NULL,
    DisposedOn DATE NOT NULL,
    Method VARCHAR(20) NOT NULL,
    Proceeds DECIMAL(12, 2) NULL,
    ApprovedBy VARCHAR(40) NOT NULL,
    CONSTRAINT PK_Disposal PRIMARY KEY (DisposalId)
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

ALTER TABLE dbo.Asset ADD CONSTRAINT FK_Asset_AssetCategory FOREIGN KEY (AssetCategoryId) REFERENCES dbo.AssetCategory (AssetCategoryId);
ALTER TABLE dbo.Asset ADD CONSTRAINT FK_Asset_Location FOREIGN KEY (LocationId) REFERENCES dbo.Location (LocationId);
ALTER TABLE dbo.Asset ADD CONSTRAINT FK_Asset_Supplier FOREIGN KEY (SupplierId) REFERENCES dbo.Supplier (SupplierId);
ALTER TABLE dbo.Assignment ADD CONSTRAINT FK_Assignment_Asset FOREIGN KEY (AssetId) REFERENCES dbo.Asset (AssetId);
ALTER TABLE dbo.Assignment ADD CONSTRAINT FK_Assignment_Employee FOREIGN KEY (EmployeeId) REFERENCES dbo.Employee (EmployeeId);
ALTER TABLE dbo.MaintenanceRecord ADD CONSTRAINT FK_MaintenanceRecord_Asset FOREIGN KEY (AssetId) REFERENCES dbo.Asset (AssetId);
ALTER TABLE dbo.MaintenanceRecord ADD CONSTRAINT FK_MaintenanceRecord_Supplier FOREIGN KEY (SupplierId) REFERENCES dbo.Supplier (SupplierId);
ALTER TABLE dbo.PurchaseOrder ADD CONSTRAINT FK_PurchaseOrder_Supplier FOREIGN KEY (SupplierId) REFERENCES dbo.Supplier (SupplierId);
ALTER TABLE dbo.PurchaseOrderLine ADD CONSTRAINT FK_PurchaseOrderLine_PurchaseOrder FOREIGN KEY (PurchaseOrderId) REFERENCES dbo.PurchaseOrder (PurchaseOrderId);
ALTER TABLE dbo.PurchaseOrderLine ADD CONSTRAINT FK_PurchaseOrderLine_AssetCategory FOREIGN KEY (AssetCategoryId) REFERENCES dbo.AssetCategory (AssetCategoryId);
ALTER TABLE dbo.Disposal ADD CONSTRAINT FK_Disposal_Asset FOREIGN KEY (AssetId) REFERENCES dbo.Asset (AssetId);
GO
