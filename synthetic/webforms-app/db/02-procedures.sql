-- Larkspur Helpdesk: stored procedures.
GO
CREATE PROCEDURE dbo.usp_TicketSearch
    @Status          varchar(12) = NULL,   -- NULL for any; 'Active' for everything not Closed
    @CategoryId      int = NULL,
    @AssignedStaffId int = NULL,           -- 0 for unassigned
    @Text            nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.TicketId, t.Subject, t.RequesterName, t.RequesterEmail, c.Name AS CategoryName, t.Priority, t.Status,
           t.AssignedStaffId, ISNULL(s.DisplayName, '') AS AssignedTo, t.OpenedOn, t.DueOn, t.ClosedOn,
           CASE WHEN t.Status NOT IN ('Resolved', 'Closed') AND t.DueOn < GETDATE() THEN 1 ELSE 0 END AS IsOverdue,
           (SELECT COUNT(*) FROM dbo.TicketComment tc WHERE tc.TicketId = t.TicketId) AS CommentCount
    FROM dbo.Ticket t
    JOIN dbo.Category c ON c.CategoryId = t.CategoryId
    LEFT JOIN dbo.Staff s ON s.StaffId = t.AssignedStaffId
    WHERE (@Status IS NULL OR t.Status = @Status OR (@Status = 'Active' AND t.Status <> 'Closed'))
      AND (@CategoryId IS NULL OR t.CategoryId = @CategoryId)
      AND (@AssignedStaffId IS NULL OR t.AssignedStaffId = @AssignedStaffId OR (@AssignedStaffId = 0 AND t.AssignedStaffId IS NULL))
      AND (@Text IS NULL OR t.Subject LIKE '%' + @Text + '%' OR t.RequesterName LIKE '%' + @Text + '%' OR t.RequesterEmail LIKE '%' + @Text + '%')
    ORDER BY t.OpenedOn DESC;
END
GO
CREATE PROCEDURE dbo.usp_TicketCounts
    @StaffId int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*) FROM dbo.Ticket WHERE Status = 'New')                                                  AS NewCount,
        (SELECT COUNT(*) FROM dbo.Ticket WHERE Status NOT IN ('Resolved', 'Closed') AND AssignedStaffId IS NULL) AS UnassignedCount,
        (SELECT COUNT(*) FROM dbo.Ticket WHERE Status NOT IN ('Resolved', 'Closed') AND AssignedStaffId = @StaffId) AS MineCount,
        (SELECT COUNT(*) FROM dbo.Ticket WHERE Status NOT IN ('Resolved', 'Closed') AND DueOn < GETDATE())      AS OverdueCount;
END
GO
CREATE PROCEDURE dbo.usp_TicketSummary
    @From datetime,
    @To   datetime
AS
BEGIN
    SET NOCOUNT ON;

    -- First result: by category.
    SELECT c.Name AS Category, COUNT(*) AS Opened,
           SUM(CASE WHEN t.Status IN ('Resolved', 'Closed') THEN 1 ELSE 0 END) AS Finished,
           AVG(CASE WHEN t.ClosedOn IS NOT NULL THEN DATEDIFF(hour, t.OpenedOn, t.ClosedOn) END) AS AverageHoursToClose
    FROM dbo.Ticket t
    JOIN dbo.Category c ON c.CategoryId = t.CategoryId
    WHERE t.OpenedOn >= @From AND t.OpenedOn < @To
    GROUP BY c.Name
    ORDER BY c.Name;

    -- Second result: by assignee.
    SELECT ISNULL(s.DisplayName, '(unassigned)') AS Assignee, COUNT(*) AS Opened,
           SUM(CASE WHEN t.Status IN ('Resolved', 'Closed') THEN 1 ELSE 0 END) AS Finished
    FROM dbo.Ticket t
    LEFT JOIN dbo.Staff s ON s.StaffId = t.AssignedStaffId
    WHERE t.OpenedOn >= @From AND t.OpenedOn < @To
    GROUP BY s.DisplayName
    ORDER BY Assignee;
END
GO
