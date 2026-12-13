-- Pinecrest Bookings: schema. Synthetic sample data model, invented for the quelvo-corpus repository.

CREATE TABLE dbo.Member (
    MemberId           int              IDENTITY(1,1) NOT NULL,
    FullName           nvarchar(80)     NOT NULL,
    Email              varchar(120)     NOT NULL,
    Phone              varchar(24)      NULL,
    MembershipType     varchar(16)      NOT NULL,
    JoinedOn           date             NOT NULL,
    IsActive           bit              NOT NULL,
    CONSTRAINT PK_Member PRIMARY KEY (MemberId)
);

CREATE TABLE dbo.Room (
    RoomId             int              IDENTITY(1,1) NOT NULL,
    Name               nvarchar(60)     NOT NULL,
    Capacity           int              NOT NULL,
    HourlyRate         decimal(8,2)     NOT NULL,
    HasProjector       bit              NOT NULL,
    IsActive           bit              NOT NULL,
    CONSTRAINT PK_Room PRIMARY KEY (RoomId)
);

CREATE TABLE dbo.EquipmentItem (
    EquipmentItemId    int              IDENTITY(1,1) NOT NULL,
    Name               nvarchar(60)     NOT NULL,
    DailyRate          decimal(8,2)     NOT NULL,
    QuantityOwned      int              NOT NULL,
    CONSTRAINT PK_EquipmentItem PRIMARY KEY (EquipmentItemId)
);

CREATE TABLE dbo.Booking (
    BookingId          int              IDENTITY(1,1) NOT NULL,
    RoomId             int              NOT NULL,
    MemberId           int              NOT NULL,
    Title              nvarchar(100)    NOT NULL,
    StartsAt           datetime         NOT NULL,
    EndsAt             datetime         NOT NULL,
    Attendees          int              NOT NULL,
    Status             varchar(12)      NOT NULL,
    Cost               decimal(10,2)    NOT NULL,
    CreatedBy          varchar(40)      NOT NULL,
    CreatedOn          datetime         NOT NULL,
    Notes              nvarchar(max)    NULL,
    CONSTRAINT PK_Booking PRIMARY KEY (BookingId)
);

CREATE TABLE dbo.BookingEquipment (
    BookingEquipmentId int              IDENTITY(1,1) NOT NULL,
    BookingId          int              NOT NULL,
    EquipmentItemId    int              NOT NULL,
    Quantity           int              NOT NULL,
    CONSTRAINT PK_BookingEquipment PRIMARY KEY (BookingEquipmentId)
);

CREATE TABLE dbo.AppUser (
    AppUserId          int              IDENTITY(1,1) NOT NULL,
    UserName           varchar(40)      NOT NULL,
    DisplayName        nvarchar(80)     NOT NULL,
    PasswordSalt       varchar(32)      NOT NULL,
    PasswordHash       varchar(64)      NOT NULL,
    Role               varchar(12)      NOT NULL,
    IsLocked           bit              NOT NULL,
    FailedSignIns      int              NOT NULL,
    LastSignInOn       datetime         NULL,
    CONSTRAINT PK_AppUser PRIMARY KEY (AppUserId)
);

ALTER TABLE dbo.Booking ADD CONSTRAINT FK_Booking_Room FOREIGN KEY (RoomId) REFERENCES dbo.Room (RoomId);
ALTER TABLE dbo.Booking ADD CONSTRAINT FK_Booking_Member FOREIGN KEY (MemberId) REFERENCES dbo.Member (MemberId);
ALTER TABLE dbo.BookingEquipment ADD CONSTRAINT FK_BookingEquipment_Booking FOREIGN KEY (BookingId) REFERENCES dbo.Booking (BookingId);
ALTER TABLE dbo.BookingEquipment ADD CONSTRAINT FK_BookingEquipment_Item FOREIGN KEY (EquipmentItemId) REFERENCES dbo.EquipmentItem (EquipmentItemId);
