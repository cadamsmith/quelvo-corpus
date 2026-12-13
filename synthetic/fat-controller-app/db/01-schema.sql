-- Marlowe Fleet: schema. Synthetic sample data model, invented for the quelvo-corpus repository.

CREATE TABLE dbo.Depot (
    DepotId            int              IDENTITY(1,1) NOT NULL,
    Code               varchar(8)       NOT NULL,
    Name               nvarchar(80)     NOT NULL,
    IsActive           bit              NOT NULL,
    CONSTRAINT PK_Depot PRIMARY KEY (DepotId)
);

CREATE TABLE dbo.Vehicle (
    VehicleId          int              IDENTITY(1,1) NOT NULL,
    DepotId            int              NOT NULL,
    FleetNumber        varchar(12)      NOT NULL,
    Registration       varchar(12)      NOT NULL,
    Make               nvarchar(40)     NOT NULL,
    Model              nvarchar(40)     NOT NULL,
    VehicleType        varchar(20)      NOT NULL,
    YearBuilt          int              NOT NULL,
    OdometerKm         int              NOT NULL,
    Status             varchar(16)      NOT NULL,
    AcquiredOn         date             NOT NULL,
    RetiredOn          date             NULL,
    Notes              nvarchar(max)    NULL,
    CONSTRAINT PK_Vehicle PRIMARY KEY (VehicleId)
);

CREATE TABLE dbo.Technician (
    TechnicianId       int              IDENTITY(1,1) NOT NULL,
    DepotId            int              NOT NULL,
    UserName           varchar(40)      NOT NULL,
    FullName           nvarchar(80)     NOT NULL,
    Email              varchar(120)     NOT NULL,
    HourlyRate         decimal(8,2)     NOT NULL,
    IsActive           bit              NOT NULL,
    CONSTRAINT PK_Technician PRIMARY KEY (TechnicianId)
);

CREATE TABLE dbo.WorkOrder (
    WorkOrderId        int              IDENTITY(1,1) NOT NULL,
    VehicleId          int              NOT NULL,
    TechnicianId       int              NULL,
    Reference          varchar(16)      NOT NULL,
    Title              nvarchar(120)    NOT NULL,
    Description        nvarchar(max)    NULL,
    Priority           varchar(10)      NOT NULL,
    Status             varchar(16)      NOT NULL,
    OpenedOn           datetime         NOT NULL,
    OpenedBy           varchar(40)      NOT NULL,
    DueOn              date             NULL,
    ClosedOn           datetime         NULL,
    ClosedBy           varchar(40)      NULL,
    OdometerKm         int              NULL,
    LabourHours        decimal(6,2)     NOT NULL,
    TotalCost          decimal(12,2)    NOT NULL,
    CONSTRAINT PK_WorkOrder PRIMARY KEY (WorkOrderId)
);

CREATE TABLE dbo.Part (
    PartId             int              IDENTITY(1,1) NOT NULL,
    PartNumber         varchar(24)      NOT NULL,
    Description        nvarchar(120)    NOT NULL,
    UnitCost           decimal(10,2)    NOT NULL,
    QuantityOnHand     int              NOT NULL,
    ReorderLevel       int              NOT NULL,
    IsActive           bit              NOT NULL,
    CONSTRAINT PK_Part PRIMARY KEY (PartId)
);

CREATE TABLE dbo.WorkOrderLine (
    WorkOrderLineId    int              IDENTITY(1,1) NOT NULL,
    WorkOrderId        int              NOT NULL,
    PartId             int              NOT NULL,
    Quantity           int              NOT NULL,
    UnitCost           decimal(10,2)    NOT NULL,
    AddedOn            datetime         NOT NULL,
    AddedBy            varchar(40)      NOT NULL,
    CONSTRAINT PK_WorkOrderLine PRIMARY KEY (WorkOrderLineId)
);

CREATE TABLE dbo.Inspection (
    InspectionId       int              IDENTITY(1,1) NOT NULL,
    VehicleId          int              NOT NULL,
    InspectionType     varchar(20)      NOT NULL,
    DueOn              date             NOT NULL,
    CompletedOn        date             NULL,
    Result             varchar(12)      NULL,
    InspectorName      nvarchar(80)     NULL,
    Notes              nvarchar(max)    NULL,
    CONSTRAINT PK_Inspection PRIMARY KEY (InspectionId)
);

CREATE TABLE dbo.AuditEntry (
    AuditEntryId       int              IDENTITY(1,1) NOT NULL,
    EntityName         varchar(40)      NOT NULL,
    EntityId           int              NOT NULL,
    Action             varchar(20)      NOT NULL,
    UserName           varchar(40)      NOT NULL,
    OccurredOn         datetime         NOT NULL,
    Detail             nvarchar(max)    NULL,
    CONSTRAINT PK_AuditEntry PRIMARY KEY (AuditEntryId)
);

ALTER TABLE dbo.Vehicle ADD CONSTRAINT FK_Vehicle_Depot FOREIGN KEY (DepotId) REFERENCES dbo.Depot (DepotId);
ALTER TABLE dbo.Technician ADD CONSTRAINT FK_Technician_Depot FOREIGN KEY (DepotId) REFERENCES dbo.Depot (DepotId);
ALTER TABLE dbo.WorkOrder ADD CONSTRAINT FK_WorkOrder_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicle (VehicleId);
ALTER TABLE dbo.WorkOrder ADD CONSTRAINT FK_WorkOrder_Technician FOREIGN KEY (TechnicianId) REFERENCES dbo.Technician (TechnicianId);
ALTER TABLE dbo.WorkOrderLine ADD CONSTRAINT FK_WorkOrderLine_WorkOrder FOREIGN KEY (WorkOrderId) REFERENCES dbo.WorkOrder (WorkOrderId);
ALTER TABLE dbo.WorkOrderLine ADD CONSTRAINT FK_WorkOrderLine_Part FOREIGN KEY (PartId) REFERENCES dbo.Part (PartId);
ALTER TABLE dbo.Inspection ADD CONSTRAINT FK_Inspection_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicle (VehicleId);
