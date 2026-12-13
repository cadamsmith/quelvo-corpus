-- Pinecrest Bookings: stored procedures.
GO
CREATE PROCEDURE dbo.usp_RoomAvailability
    @Day date
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.RoomId, r.Name, r.Capacity,
           COUNT(b.BookingId)                                         AS BookingCount,
           ISNULL(SUM(DATEDIFF(minute, b.StartsAt, b.EndsAt)), 0)     AS BookedMinutes,
           MIN(b.StartsAt)                                            AS FirstStart,
           MAX(b.EndsAt)                                              AS LastEnd
    FROM dbo.Room r
    LEFT JOIN dbo.Booking b
           ON b.RoomId = r.RoomId
          AND b.Status <> 'Cancelled'
          AND CAST(b.StartsAt AS date) = @Day
    WHERE r.IsActive = 1
    GROUP BY r.RoomId, r.Name, r.Capacity
    ORDER BY r.Name;
END
GO
CREATE PROCEDURE dbo.usp_MonthlyRevenue
    @Year int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT MONTH(b.StartsAt) AS RevenueMonth,
           COUNT(*)          AS BookingCount,
           CAST(SUM(b.Cost) AS decimal(14, 2)) AS Revenue
    FROM dbo.Booking b
    WHERE YEAR(b.StartsAt) = @Year AND b.Status <> 'Cancelled'
    GROUP BY MONTH(b.StartsAt)
    ORDER BY RevenueMonth;
END
GO
