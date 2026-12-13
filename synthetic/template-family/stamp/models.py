"""The four database-first models. Invented; shaped like typical in-house EDMX models."""

from edmx import FK, Entity, Function, Model, Param, Prop


def P(name, sql, length=None, null=False, ident=False, prec=None, scale=None):
    return Prop(name, sql, length, null, ident, prec, scale)


def key(name):
    return P(name, "int", ident=True)


def dec(name, prec, scale, null=False):
    return P(name, "decimal", null=null, prec=prec, scale=scale)


def audit():
    return Entity("AuditEntry", [key("AuditEntryId"), P("EntityName", "varchar", 40), P("EntityId", "int"),
                                 P("Action", "varchar", 20), P("UserName", "varchar", 40), P("OccurredOn", "datetime"),
                                 P("Detail", "nvarchar", "max", null=True)])


# --- 2015: visitors -------------------------------------------------------------------------------------------

VISITORS = Model("VisitorsModel", "VisitorsEntities", "Fenwick.Visitors.Web.Data", "FenwickVisitors", [
    Entity("Site", [key("SiteId"), P("Code", "varchar", 8), P("Name", "nvarchar", 80), P("Address", "nvarchar", 200, null=True),
                    P("IsActive", "bit")], display="Name"),
    Entity("Host", [key("HostId"), P("SiteId", "int"), P("FullName", "nvarchar", 80), P("Email", "varchar", 120),
                    P("Phone", "varchar", 30, null=True), P("Department", "nvarchar", 60, null=True), P("IsActive", "bit")],
           [FK("SiteId", "Site")]),
    Entity("Visitor", [key("VisitorId"), P("FirstName", "nvarchar", 50), P("LastName", "nvarchar", 50),
                       P("Company", "nvarchar", 100, null=True), P("Email", "varchar", 120, null=True),
                       P("Phone", "varchar", 30, null=True), P("CreatedOn", "datetime")], display="LastName"),
    Entity("Badge", [key("BadgeId"), P("SiteId", "int"), P("BadgeNumber", "varchar", 12), P("BadgeType", "varchar", 20),
                     P("IsIssued", "bit")], [FK("SiteId", "Site")]),
    Entity("Visit", [key("VisitId"), P("VisitorId", "int"), P("HostId", "int"), P("SiteId", "int"), P("BadgeId", "int", null=True),
                     P("Purpose", "nvarchar", 200), P("ExpectedOn", "datetime"), P("SignedInOn", "datetime", null=True),
                     P("SignedOutOn", "datetime", null=True), P("VehicleRegistration", "varchar", 12, null=True),
                     P("Notes", "nvarchar", "max", null=True)],
           [FK("VisitorId", "Visitor"), FK("HostId", "Host"), FK("SiteId", "Site"), FK("BadgeId", "Badge")], display="Purpose"),
])

# --- 2017: training -------------------------------------------------------------------------------------------

COURSE_COLUMNS = "c.CourseId, c.DepartmentId, c.Code, c.Title, c.Description, c.DurationHours, c.ValidForMonths, c.IsMandatory, c.IsActive"

TRAINING = Model("TrainingModel", "TrainingEntities", "Fenwick.Training.Web.Data", "FenwickTraining", [
    Entity("Department", [key("DepartmentId"), P("Code", "varchar", 10), P("Name", "nvarchar", 80), P("IsActive", "bit")],
           display="Name"),
    Entity("Trainer", [key("TrainerId"), P("FullName", "nvarchar", 80), P("Email", "varchar", 120), P("IsExternal", "bit"),
                       P("Company", "nvarchar", 100, null=True)]),
    Entity("Course", [key("CourseId"), P("DepartmentId", "int", null=True), P("Code", "varchar", 12), P("Title", "nvarchar", 120),
                      P("Description", "nvarchar", "max", null=True), dec("DurationHours", 5, 2),
                      P("ValidForMonths", "int", null=True), P("IsMandatory", "bit"), P("IsActive", "bit")],
           [FK("DepartmentId", "Department")], display="Title"),
    Entity("CourseSession", [key("CourseSessionId"), P("CourseId", "int"), P("TrainerId", "int", null=True),
                             P("StartsOn", "datetime"), P("EndsOn", "datetime"), P("Location", "nvarchar", 80),
                             P("Capacity", "int"), P("Status", "varchar", 16)],
           [FK("CourseId", "Course"), FK("TrainerId", "Trainer")], display="Location"),
    Entity("Employee", [key("EmployeeId"), P("DepartmentId", "int"), P("EmployeeNumber", "varchar", 10),
                        P("FullName", "nvarchar", 80), P("Email", "varchar", 120), P("JobTitle", "nvarchar", 80, null=True),
                        P("IsActive", "bit")], [FK("DepartmentId", "Department")], display="FullName"),
    Entity("Enrollment", [key("EnrollmentId"), P("CourseSessionId", "int"), P("EmployeeId", "int"), P("EnrolledOn", "datetime"),
                          P("Status", "varchar", 16), dec("Score", 5, 2, null=True), P("CompletedOn", "datetime", null=True)],
           [FK("CourseSessionId", "CourseSession"), FK("EmployeeId", "Employee")]),
    Entity("Certification", [key("CertificationId"), P("EmployeeId", "int"), P("CourseId", "int"), P("IssuedOn", "date"),
                             P("ExpiresOn", "date", null=True), P("CertificateNumber", "varchar", 20)],
           [FK("EmployeeId", "Employee"), FK("CourseId", "Course")]),
    audit(),
], [
    Function("usp_TrainingDashboard", [], ("complex", [P("OpenSessions", "int"), P("EnrolledThisMonth", "int"),
                                                       P("CompletedThisMonth", "int"), P("CertificationsExpiringSoon", "int"),
                                                       P("EmployeesMissingMandatory", "int")]), """
    DECLARE @MonthStart DATE = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
    SELECT
        (SELECT COUNT(*) FROM dbo.CourseSession WHERE Status = 'Open') AS OpenSessions,
        (SELECT COUNT(*) FROM dbo.Enrollment WHERE EnrolledOn >= @MonthStart) AS EnrolledThisMonth,
        (SELECT COUNT(*) FROM dbo.Enrollment WHERE CompletedOn >= @MonthStart) AS CompletedThisMonth,
        (SELECT COUNT(*) FROM dbo.Certification WHERE ExpiresOn BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 60, GETDATE())) AS CertificationsExpiringSoon,
        (SELECT COUNT(*) FROM dbo.Employee e WHERE e.IsActive = 1 AND EXISTS (
            SELECT 1 FROM dbo.Course c WHERE c.IsMandatory = 1 AND c.IsActive = 1
              AND NOT EXISTS (SELECT 1 FROM dbo.Certification x WHERE x.EmployeeId = e.EmployeeId AND x.CourseId = c.CourseId))) AS EmployeesMissingMandatory;"""),
    Function("usp_ExpiringCertifications", [Param("WithinDays", "int")], ("complex", [
        P("CertificationId", "int"), P("EmployeeNumber", "varchar", 10), P("FullName", "nvarchar", 80),
        P("DepartmentName", "nvarchar", 80), P("CourseCode", "varchar", 12), P("CourseTitle", "nvarchar", 120),
        P("ExpiresOn", "date"), P("DaysLeft", "int")]), """
    SELECT x.CertificationId, e.EmployeeNumber, e.FullName, d.Name AS DepartmentName, c.Code AS CourseCode,
           c.Title AS CourseTitle, x.ExpiresOn, DATEDIFF(DAY, CAST(GETDATE() AS DATE), x.ExpiresOn) AS DaysLeft
    FROM dbo.Certification x
    JOIN dbo.Employee e ON e.EmployeeId = x.EmployeeId
    JOIN dbo.Department d ON d.DepartmentId = e.DepartmentId
    JOIN dbo.Course c ON c.CourseId = x.CourseId
    WHERE x.ExpiresOn BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, @WithinDays, GETDATE())
    ORDER BY x.ExpiresOn;"""),
    Function("usp_CoursesForDepartment", [Param("DepartmentId", "int")], ("entity", "Course"), """
    SELECT %s
    FROM dbo.Course c
    WHERE c.IsActive = 1 AND (c.DepartmentId = @DepartmentId OR c.DepartmentId IS NULL)
    ORDER BY c.Code;""" % COURSE_COLUMNS),
    Function("usp_EmployeesWithoutCourse", [Param("CourseId", "int")], ("scalar", "int"), """
    SELECT e.EmployeeId
    FROM dbo.Employee e
    WHERE e.IsActive = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.Certification x WHERE x.EmployeeId = e.EmployeeId AND x.CourseId = @CourseId);"""),
    Function("usp_EnrolEmployee", [Param("CourseSessionId", "int"), Param("EmployeeId", "int"),
                                   Param("EnrollmentId", "int", output=True)], None, """
    IF EXISTS (SELECT 1 FROM dbo.Enrollment WHERE CourseSessionId = @CourseSessionId AND EmployeeId = @EmployeeId)
    BEGIN
        SELECT @EnrollmentId = EnrollmentId FROM dbo.Enrollment WHERE CourseSessionId = @CourseSessionId AND EmployeeId = @EmployeeId;
        RETURN;
    END
    INSERT dbo.Enrollment (CourseSessionId, EmployeeId, EnrolledOn, Status) VALUES (@CourseSessionId, @EmployeeId, GETDATE(), 'Enrolled');
    SET @EnrollmentId = SCOPE_IDENTITY();"""),
])

# --- 2019: permits (two models on two databases) ----------------------------------------------------------------

PERMITS = Model("PermitsModel", "PermitsEntities", "Fenwick.Permits.Web.Data", "FenwickPermits", [
    Entity("PermitType", [key("PermitTypeId"), P("Code", "varchar", 10), P("Name", "nvarchar", 80), dec("BaseFee", 10, 2),
                          P("InspectionsRequired", "int"), P("IsActive", "bit")], display="Name"),
    Entity("Applicant", [key("ApplicantId"), P("FullName", "nvarchar", 100), P("Organisation", "nvarchar", 120, null=True),
                         P("Email", "varchar", 120), P("Phone", "varchar", 30, null=True),
                         P("AddressLine", "nvarchar", 200, null=True), P("CreatedOn", "datetime")]),
    Entity("Parcel", [key("ParcelId"), P("Reference", "varchar", 20), P("AddressLine", "nvarchar", 200), P("WardCode", "varchar", 8),
                      dec("AreaSqm", 12, 2, null=True)]),
    Entity("Permit", [key("PermitId"), P("PermitNumber", "varchar", 20, null=True), P("PermitTypeId", "int"), P("ApplicantId", "int"),
                      P("ParcelId", "int"), P("Description", "nvarchar", "max"), P("Status", "varchar", 16),
                      P("SubmittedOn", "datetime", null=True), P("DecidedOn", "datetime", null=True),
                      P("DecidedBy", "varchar", 40, null=True), P("ValidUntil", "date", null=True)],
           [FK("PermitTypeId", "PermitType"), FK("ApplicantId", "Applicant"), FK("ParcelId", "Parcel")], display="PermitNumber"),
    Entity("Inspection", [key("InspectionId"), P("PermitId", "int"), P("ScheduledFor", "datetime"),
                          P("InspectorUserName", "varchar", 40, null=True), P("Outcome", "varchar", 16, null=True),
                          P("CompletedOn", "datetime", null=True), P("Notes", "nvarchar", "max", null=True)],
           [FK("PermitId", "Permit")]),
    Entity("Fee", [key("FeeId"), P("PermitId", "int"), P("FeeCode", "varchar", 10), dec("Amount", 10, 2), P("RaisedOn", "datetime"),
                   P("IsWaived", "bit")], [FK("PermitId", "Permit")]),
    Entity("Payment", [key("PaymentId"), P("FeeId", "int"), dec("Amount", 10, 2), P("PaidOn", "datetime"), P("Method", "varchar", 16),
                       P("Reference", "varchar", 40, null=True)], [FK("FeeId", "Fee")]),
    Entity("PermitNote", [key("PermitNoteId"), P("PermitId", "int"), P("Body", "nvarchar", "max"), P("CreatedBy", "varchar", 40),
                          P("CreatedOn", "datetime")], [FK("PermitId", "Permit")], set_name="PermitNotes", display="CreatedBy"),
    audit(),
], [
    Function("usp_PermitQueue", [Param("Status", "varchar", 16)], ("complex", [
        P("PermitId", "int"), P("PermitNumber", "varchar", 20, null=True), P("TypeName", "nvarchar", 80),
        P("ApplicantName", "nvarchar", 100), P("ParcelReference", "varchar", 20), P("Status", "varchar", 16),
        P("SubmittedOn", "datetime", null=True), P("DaysWaiting", "int", null=True)]), """
    SELECT p.PermitId, p.PermitNumber, t.Name AS TypeName, a.FullName AS ApplicantName, x.Reference AS ParcelReference,
           p.Status, p.SubmittedOn, DATEDIFF(DAY, p.SubmittedOn, GETDATE()) AS DaysWaiting
    FROM dbo.Permit p
    JOIN dbo.PermitType t ON t.PermitTypeId = p.PermitTypeId
    JOIN dbo.Applicant a ON a.ApplicantId = p.ApplicantId
    JOIN dbo.Parcel x ON x.ParcelId = p.ParcelId
    WHERE @Status IS NULL OR p.Status = @Status
    ORDER BY p.SubmittedOn;"""),
    Function("usp_NextPermitNumber", [Param("Prefix", "varchar", 10), Param("PermitNumber", "varchar", 20, output=True)], None, """
    SET @PermitNumber = @Prefix + '-' + RIGHT('000000' + CAST(NEXT VALUE FOR dbo.PermitNumberSequence AS VARCHAR(6)), 6);"""),
    Function("usp_FeesDue", [Param("AsOf", "date")], ("complex", [
        P("FeeId", "int"), P("PermitNumber", "varchar", 20, null=True), P("ApplicantName", "nvarchar", 100),
        P("FeeCode", "varchar", 10), dec("Amount", 10, 2), dec("Paid", 10, 2), dec("Outstanding", 10, 2),
        P("RaisedOn", "datetime")]), """
    SELECT f.FeeId, p.PermitNumber, a.FullName AS ApplicantName, f.FeeCode, f.Amount,
           ISNULL(SUM(y.Amount), 0) AS Paid, f.Amount - ISNULL(SUM(y.Amount), 0) AS Outstanding, f.RaisedOn
    FROM dbo.Fee f
    JOIN dbo.Permit p ON p.PermitId = f.PermitId
    JOIN dbo.Applicant a ON a.ApplicantId = p.ApplicantId
    LEFT JOIN dbo.Payment y ON y.FeeId = f.FeeId AND y.PaidOn <= @AsOf
    WHERE f.IsWaived = 0 AND f.RaisedOn <= @AsOf
    GROUP BY f.FeeId, p.PermitNumber, a.FullName, f.FeeCode, f.Amount, f.RaisedOn
    HAVING f.Amount - ISNULL(SUM(y.Amount), 0) > 0
    ORDER BY f.RaisedOn;"""),
    Function("usp_RecalculateFees", [Param("PermitId", "int")], None, """
    UPDATE f SET f.Amount = t.BaseFee
    FROM dbo.Fee f
    JOIN dbo.Permit p ON p.PermitId = f.PermitId
    JOIN dbo.PermitType t ON t.PermitTypeId = p.PermitTypeId
    WHERE f.PermitId = @PermitId AND f.FeeCode = 'BASE' AND f.IsWaived = 0;"""),
])
PERMITS.extra_schema = "CREATE SEQUENCE dbo.PermitNumberSequence AS INT START WITH 1 INCREMENT BY 1;\nGO\n"

REFERENCE = Model("ReferenceModel", "ReferenceEntities", "Fenwick.Permits.Web.Data.Reference", "FenwickReference", [
    Entity("Ward", [key("WardId"), P("Code", "varchar", 8), P("Name", "nvarchar", 80)], display="Name"),
    Entity("Street", [key("StreetId"), P("WardId", "int"), P("Name", "nvarchar", 120), P("Locality", "nvarchar", 80, null=True)],
           [FK("WardId", "Ward")]),
    Entity("FeeSchedule", [key("FeeScheduleId"), P("FeeCode", "varchar", 10), P("Description", "nvarchar", 120),
                           dec("Amount", 10, 2), P("EffectiveFrom", "date"), P("EffectiveTo", "date", null=True)],
           set_name="FeeSchedules"),
], [
    Function("usp_AddressSearch", [Param("Term", "nvarchar", 100)], ("complex", [
        P("StreetId", "int"), P("StreetName", "nvarchar", 120), P("Locality", "nvarchar", 80, null=True),
        P("WardCode", "varchar", 8), P("WardName", "nvarchar", 80)]), """
    SELECT TOP (20) s.StreetId, s.Name AS StreetName, s.Locality, w.Code AS WardCode, w.Name AS WardName
    FROM dbo.Street s
    JOIN dbo.Ward w ON w.WardId = s.WardId
    WHERE s.Name LIKE @Term + '%'
    ORDER BY s.Name;"""),
])

# --- 2021: assets (model in its own class library) ---------------------------------------------------------------

ASSET_COLUMNS = ("a.AssetId, a.AssetTag, a.AssetCategoryId, a.LocationId, a.SupplierId, a.Description, a.SerialNumber, "
                 "a.PurchasedOn, a.PurchaseCost, a.Status, a.NextMaintenanceOn")

ASSETS = Model("AssetsModel", "AssetsEntities", "Fenwick.Assets.Data", "FenwickAssets", [
    Entity("Location", [key("LocationId"), P("Code", "varchar", 10), P("Name", "nvarchar", 80), P("Building", "nvarchar", 80, null=True),
                        P("Floor", "varchar", 8, null=True), P("IsActive", "bit")], display="Name"),
    Entity("AssetCategory", [key("AssetCategoryId"), P("Name", "nvarchar", 60), P("UsefulLifeYears", "int"),
                             P("DepreciationMethod", "varchar", 16)], set_name="AssetCategories"),
    Entity("Supplier", [key("SupplierId"), P("Name", "nvarchar", 100), P("ContactEmail", "varchar", 120, null=True),
                        P("Phone", "varchar", 30, null=True), P("IsActive", "bit")]),
    Entity("Employee", [key("EmployeeId"), P("EmployeeNumber", "varchar", 10), P("FullName", "nvarchar", 80), P("Email", "varchar", 120),
                        P("IsActive", "bit")], display="FullName"),
    Entity("Asset", [key("AssetId"), P("AssetTag", "varchar", 16), P("AssetCategoryId", "int"), P("LocationId", "int"),
                     P("SupplierId", "int", null=True), P("Description", "nvarchar", 200), P("SerialNumber", "varchar", 40, null=True),
                     P("PurchasedOn", "date"), dec("PurchaseCost", 12, 2), P("Status", "varchar", 16),
                     P("NextMaintenanceOn", "date", null=True)],
           [FK("AssetCategoryId", "AssetCategory", nav="Category"), FK("LocationId", "Location"), FK("SupplierId", "Supplier")]),
    Entity("Assignment", [key("AssignmentId"), P("AssetId", "int"), P("EmployeeId", "int"), P("AssignedOn", "datetime"),
                          P("ReturnedOn", "datetime", null=True), P("Notes", "nvarchar", "max", null=True)],
           [FK("AssetId", "Asset"), FK("EmployeeId", "Employee")], display="Notes"),
    Entity("MaintenanceRecord", [key("MaintenanceRecordId"), P("AssetId", "int"), P("SupplierId", "int", null=True),
                                 P("PerformedOn", "date"), P("Description", "nvarchar", 400), dec("Cost", 10, 2),
                                 P("PerformedBy", "nvarchar", 80)],
           [FK("AssetId", "Asset"), FK("SupplierId", "Supplier")]),
    Entity("PurchaseOrder", [key("PurchaseOrderId"), P("OrderNumber", "varchar", 16), P("SupplierId", "int"), P("OrderedOn", "date"),
                             P("Status", "varchar", 16), dec("Total", 12, 2)], [FK("SupplierId", "Supplier")]),
    Entity("PurchaseOrderLine", [key("PurchaseOrderLineId"), P("PurchaseOrderId", "int"), P("AssetCategoryId", "int"),
                                 P("Description", "nvarchar", 200), P("Quantity", "int"), dec("UnitCost", 12, 2)],
           [FK("PurchaseOrderId", "PurchaseOrder"), FK("AssetCategoryId", "AssetCategory", nav="Category")]),
    Entity("Disposal", [key("DisposalId"), P("AssetId", "int"), P("DisposedOn", "date"), P("Method", "varchar", 20),
                        dec("Proceeds", 12, 2, null=True), P("ApprovedBy", "varchar", 40)], [FK("AssetId", "Asset")]),
    audit(),
], [
    Function("usp_DepreciationSchedule", [Param("AsOf", "date")], ("complex", [
        P("AssetId", "int"), P("AssetTag", "varchar", 16), P("CategoryName", "nvarchar", 60), P("PurchasedOn", "date"),
        dec("PurchaseCost", 12, 2), dec("AgeYears", 6, 2), dec("BookValue", 12, 2)]), """
    SELECT a.AssetId, a.AssetTag, c.Name AS CategoryName, a.PurchasedOn, a.PurchaseCost,
           CAST(DATEDIFF(DAY, a.PurchasedOn, @AsOf) / 365.25 AS DECIMAL(6, 2)) AS AgeYears,
           CAST(CASE WHEN DATEDIFF(DAY, a.PurchasedOn, @AsOf) / 365.25 >= c.UsefulLifeYears THEN 0
                     ELSE a.PurchaseCost * (1 - (DATEDIFF(DAY, a.PurchasedOn, @AsOf) / 365.25) / c.UsefulLifeYears) END AS DECIMAL(12, 2)) AS BookValue
    FROM dbo.Asset a
    JOIN dbo.AssetCategory c ON c.AssetCategoryId = a.AssetCategoryId
    WHERE a.Status <> 'Disposed'
    ORDER BY a.AssetTag;"""),
    Function("usp_AssetsDueForMaintenance", [Param("WithinDays", "int")], ("entity", "Asset"), """
    SELECT %s
    FROM dbo.Asset a
    WHERE a.Status = 'InService' AND a.NextMaintenanceOn <= DATEADD(DAY, @WithinDays, GETDATE())
    ORDER BY a.NextMaintenanceOn;""" % ASSET_COLUMNS),
    Function("usp_AssetCountByLocation", [], ("complex", [P("LocationId", "int"), P("LocationName", "nvarchar", 80),
                                                         P("AssetCount", "int"), dec("TotalCost", 14, 2)]), """
    SELECT l.LocationId, l.Name AS LocationName, COUNT(a.AssetId) AS AssetCount, ISNULL(SUM(a.PurchaseCost), 0) AS TotalCost
    FROM dbo.Location l
    LEFT JOIN dbo.Asset a ON a.LocationId = l.LocationId AND a.Status <> 'Disposed'
    WHERE l.IsActive = 1
    GROUP BY l.LocationId, l.Name
    ORDER BY l.Name;"""),
    Function("usp_ArchiveDisposals", [Param("Before", "date")], None, """
    UPDATE dbo.Asset SET Status = 'Archived'
    WHERE Status = 'Disposed' AND AssetId IN (SELECT AssetId FROM dbo.Disposal WHERE DisposedOn < @Before);"""),
    Function("usp_AssetTagsForLocation", [Param("LocationId", "int")], ("scalar", "varchar"), """
    SELECT a.AssetTag FROM dbo.Asset a WHERE a.LocationId = @LocationId AND a.Status <> 'Disposed' ORDER BY a.AssetTag;"""),
])

for _m in (VISITORS, TRAINING, REFERENCE, ASSETS):
    _m.extra_schema = ""
