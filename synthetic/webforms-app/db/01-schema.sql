-- Larkspur Helpdesk: schema. Synthetic sample data model, invented for the quelvo-corpus repository.

CREATE TABLE dbo.Category (
    CategoryId   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Category PRIMARY KEY,
    Name         nvarchar(60)  NOT NULL,
    IsActive     bit           NOT NULL CONSTRAINT DF_Category_IsActive DEFAULT (1)
);

CREATE TABLE dbo.Staff (
    StaffId      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Staff PRIMARY KEY,
    UserName     varchar(40)   NOT NULL CONSTRAINT UQ_Staff_UserName UNIQUE,
    DisplayName  nvarchar(80)  NOT NULL,
    PasswordSalt varchar(32)   NOT NULL,
    PasswordHash varchar(64)   NOT NULL,
    Role         varchar(12)   NOT NULL,   -- Agent or Lead
    IsActive     bit           NOT NULL CONSTRAINT DF_Staff_IsActive DEFAULT (1),
    LastSignInOn datetime      NULL
);

CREATE TABLE dbo.Ticket (
    TicketId        int IDENTITY(1000,1) NOT NULL CONSTRAINT PK_Ticket PRIMARY KEY,
    Subject         nvarchar(140) NOT NULL,
    Description     nvarchar(max) NOT NULL,
    RequesterName   nvarchar(80)  NOT NULL,
    RequesterEmail  varchar(120)  NOT NULL,
    CategoryId      int           NOT NULL CONSTRAINT FK_Ticket_Category REFERENCES dbo.Category (CategoryId),
    Priority        varchar(10)   NOT NULL,   -- Low, Normal, High
    Status          varchar(12)   NOT NULL,   -- New, Open, Waiting, Resolved, Closed
    AssignedStaffId int           NULL CONSTRAINT FK_Ticket_Staff REFERENCES dbo.Staff (StaffId),
    OpenedOn        datetime      NOT NULL,
    DueOn           datetime      NULL,
    ClosedOn        datetime      NULL
);

CREATE TABLE dbo.TicketComment (
    TicketCommentId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TicketComment PRIMARY KEY,
    TicketId        int           NOT NULL CONSTRAINT FK_TicketComment_Ticket REFERENCES dbo.Ticket (TicketId),
    StaffId         int           NOT NULL CONSTRAINT FK_TicketComment_Staff REFERENCES dbo.Staff (StaffId),
    Body            nvarchar(max) NOT NULL,
    IsInternal      bit           NOT NULL,
    CreatedOn       datetime      NOT NULL
);

CREATE TABLE dbo.Attachment (
    AttachmentId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Attachment PRIMARY KEY,
    TicketId     int           NOT NULL CONSTRAINT FK_Attachment_Ticket REFERENCES dbo.Ticket (TicketId),
    FileName     nvarchar(200) NOT NULL,
    ContentType  varchar(100)  NOT NULL,
    SizeBytes    int           NOT NULL,
    StoredName   varchar(60)   NOT NULL,   -- file name under App_Data/uploads
    UploadedOn   datetime      NOT NULL
);
