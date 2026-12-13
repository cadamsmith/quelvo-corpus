-- FenwickTraining: stored procedures imported into the TrainingModel model.
SET NOCOUNT ON;
GO

CREATE PROCEDURE dbo.usp_TrainingDashboard
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @MonthStart DATE = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
    SELECT
        (SELECT COUNT(*) FROM dbo.CourseSession WHERE Status = 'Open') AS OpenSessions,
        (SELECT COUNT(*) FROM dbo.Enrollment WHERE EnrolledOn >= @MonthStart) AS EnrolledThisMonth,
        (SELECT COUNT(*) FROM dbo.Enrollment WHERE CompletedOn >= @MonthStart) AS CompletedThisMonth,
        (SELECT COUNT(*) FROM dbo.Certification WHERE ExpiresOn BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 60, GETDATE())) AS CertificationsExpiringSoon,
        (SELECT COUNT(*) FROM dbo.Employee e WHERE e.IsActive = 1 AND EXISTS (
            SELECT 1 FROM dbo.Course c WHERE c.IsMandatory = 1 AND c.IsActive = 1
              AND NOT EXISTS (SELECT 1 FROM dbo.Certification x WHERE x.EmployeeId = e.EmployeeId AND x.CourseId = c.CourseId))) AS EmployeesMissingMandatory;
END
GO

CREATE PROCEDURE dbo.usp_ExpiringCertifications
    @WithinDays INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT x.CertificationId, e.EmployeeNumber, e.FullName, d.Name AS DepartmentName, c.Code AS CourseCode,
           c.Title AS CourseTitle, x.ExpiresOn, DATEDIFF(DAY, CAST(GETDATE() AS DATE), x.ExpiresOn) AS DaysLeft
    FROM dbo.Certification x
    JOIN dbo.Employee e ON e.EmployeeId = x.EmployeeId
    JOIN dbo.Department d ON d.DepartmentId = e.DepartmentId
    JOIN dbo.Course c ON c.CourseId = x.CourseId
    WHERE x.ExpiresOn BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, @WithinDays, GETDATE())
    ORDER BY x.ExpiresOn;
END
GO

CREATE PROCEDURE dbo.usp_CoursesForDepartment
    @DepartmentId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.CourseId, c.DepartmentId, c.Code, c.Title, c.Description, c.DurationHours, c.ValidForMonths, c.IsMandatory, c.IsActive
    FROM dbo.Course c
    WHERE c.IsActive = 1 AND (c.DepartmentId = @DepartmentId OR c.DepartmentId IS NULL)
    ORDER BY c.Code;
END
GO

CREATE PROCEDURE dbo.usp_EmployeesWithoutCourse
    @CourseId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.EmployeeId
    FROM dbo.Employee e
    WHERE e.IsActive = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.Certification x WHERE x.EmployeeId = e.EmployeeId AND x.CourseId = @CourseId);
END
GO

CREATE PROCEDURE dbo.usp_EnrolEmployee
    @CourseSessionId INT,
    @EmployeeId INT,
    @EnrollmentId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Enrollment WHERE CourseSessionId = @CourseSessionId AND EmployeeId = @EmployeeId)
    BEGIN
        SELECT @EnrollmentId = EnrollmentId FROM dbo.Enrollment WHERE CourseSessionId = @CourseSessionId AND EmployeeId = @EmployeeId;
        RETURN;
    END
    INSERT dbo.Enrollment (CourseSessionId, EmployeeId, EnrolledOn, Status) VALUES (@CourseSessionId, @EmployeeId, GETDATE(), 'Enrolled');
    SET @EnrollmentId = SCOPE_IDENTITY();
END
GO
