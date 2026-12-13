-- Marlowe Fleet: stored procedures.
GO
CREATE PROCEDURE dbo.usp_FleetDashboardCounts
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Today date = CAST(GETDATE() AS date);

    SELECT
        (SELECT COUNT(*) FROM dbo.WorkOrder WHERE Status NOT IN ('Closed', 'Cancelled'))                                         AS OpenWorkOrders,
        (SELECT COUNT(*) FROM dbo.WorkOrder WHERE Status NOT IN ('Closed', 'Cancelled') AND DueOn IS NOT NULL AND DueOn < @Today) AS OverdueWorkOrders,
        (SELECT COUNT(*) FROM dbo.Vehicle WHERE Status = 'OffRoad')                                                              AS VehiclesOffRoad,
        (SELECT COUNT(*) FROM dbo.Inspection WHERE CompletedOn IS NULL AND DueOn <= DATEADD(day, 30, @Today))                    AS InspectionsDueSoon,
        (SELECT COUNT(*) FROM dbo.Part WHERE IsActive = 1 AND QuantityOnHand < ReorderLevel)                                     AS PartsBelowReorder;
END
GO
CREATE PROCEDURE dbo.usp_OverdueInspections
    @DepotId int = NULL,
    @AsOf    date
AS
BEGIN
    SET NOCOUNT ON;
    SELECT i.InspectionId, v.VehicleId, v.FleetNumber, v.Registration, d.Name AS DepotName, i.InspectionType, i.DueOn,
           DATEDIFF(day, i.DueOn, @AsOf) AS DaysOverdue
    FROM dbo.Inspection i
    JOIN dbo.Vehicle v ON v.VehicleId = i.VehicleId
    JOIN dbo.Depot d ON d.DepotId = v.DepotId
    WHERE i.CompletedOn IS NULL
      AND i.DueOn < @AsOf
      AND v.Status <> 'Retired'
      AND (@DepotId IS NULL OR v.DepotId = @DepotId)
    ORDER BY i.DueOn;
END
GO
CREATE PROCEDURE dbo.usp_PartUsageByMonth
    @Year int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT MONTH(l.AddedOn) AS UsageMonth, p.PartNumber, p.Description,
           SUM(l.Quantity) AS QuantityUsed,
           CAST(SUM(l.Quantity * l.UnitCost) AS decimal(14, 2)) AS TotalCost
    FROM dbo.WorkOrderLine l
    JOIN dbo.Part p ON p.PartId = l.PartId
    WHERE YEAR(l.AddedOn) = @Year
    GROUP BY MONTH(l.AddedOn), p.PartNumber, p.Description
    ORDER BY UsageMonth, p.PartNumber;
END
GO
CREATE PROCEDURE dbo.usp_RecalculateWorkOrderCost
    @WorkOrderId int
AS
BEGIN
    -- No SET NOCOUNT ON: the caller reads the number of rows changed.
    UPDATE w
    SET TotalCost = ISNULL((SELECT SUM(l.Quantity * l.UnitCost) FROM dbo.WorkOrderLine l WHERE l.WorkOrderId = w.WorkOrderId), 0)
                  + w.LabourHours * ISNULL((SELECT t.HourlyRate FROM dbo.Technician t WHERE t.TechnicianId = w.TechnicianId), 0)
    FROM dbo.WorkOrder w
    WHERE w.WorkOrderId = @WorkOrderId;
END
GO
