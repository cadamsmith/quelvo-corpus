-- FenwickAssets: stored procedures imported into the AssetsModel model.
SET NOCOUNT ON;
GO

CREATE PROCEDURE dbo.usp_DepreciationSchedule
    @AsOf DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.AssetId, a.AssetTag, c.Name AS CategoryName, a.PurchasedOn, a.PurchaseCost,
           CAST(DATEDIFF(DAY, a.PurchasedOn, @AsOf) / 365.25 AS DECIMAL(6, 2)) AS AgeYears,
           CAST(CASE WHEN DATEDIFF(DAY, a.PurchasedOn, @AsOf) / 365.25 >= c.UsefulLifeYears THEN 0
                     ELSE a.PurchaseCost * (1 - (DATEDIFF(DAY, a.PurchasedOn, @AsOf) / 365.25) / c.UsefulLifeYears) END AS DECIMAL(12, 2)) AS BookValue
    FROM dbo.Asset a
    JOIN dbo.AssetCategory c ON c.AssetCategoryId = a.AssetCategoryId
    WHERE a.Status <> 'Disposed'
    ORDER BY a.AssetTag;
END
GO

CREATE PROCEDURE dbo.usp_AssetsDueForMaintenance
    @WithinDays INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.AssetId, a.AssetTag, a.AssetCategoryId, a.LocationId, a.SupplierId, a.Description, a.SerialNumber, a.PurchasedOn, a.PurchaseCost, a.Status, a.NextMaintenanceOn
    FROM dbo.Asset a
    WHERE a.Status = 'InService' AND a.NextMaintenanceOn <= DATEADD(DAY, @WithinDays, GETDATE())
    ORDER BY a.NextMaintenanceOn;
END
GO

CREATE PROCEDURE dbo.usp_AssetCountByLocation
AS
BEGIN
    SET NOCOUNT ON;
    SELECT l.LocationId, l.Name AS LocationName, COUNT(a.AssetId) AS AssetCount, ISNULL(SUM(a.PurchaseCost), 0) AS TotalCost
    FROM dbo.Location l
    LEFT JOIN dbo.Asset a ON a.LocationId = l.LocationId AND a.Status <> 'Disposed'
    WHERE l.IsActive = 1
    GROUP BY l.LocationId, l.Name
    ORDER BY l.Name;
END
GO

CREATE PROCEDURE dbo.usp_ArchiveDisposals
    @Before DATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Asset SET Status = 'Archived'
    WHERE Status = 'Disposed' AND AssetId IN (SELECT AssetId FROM dbo.Disposal WHERE DisposedOn < @Before);
END
GO

CREATE PROCEDURE dbo.usp_AssetTagsForLocation
    @LocationId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT a.AssetTag FROM dbo.Asset a WHERE a.LocationId = @LocationId AND a.Status <> 'Disposed' ORDER BY a.AssetTag;
END
GO
