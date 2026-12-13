-- FenwickReference: stored procedures imported into the ReferenceModel model.
SET NOCOUNT ON;
GO

CREATE PROCEDURE dbo.usp_AddressSearch
    @Term NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (20) s.StreetId, s.Name AS StreetName, s.Locality, w.Code AS WardCode, w.Name AS WardName
    FROM dbo.Street s
    JOIN dbo.Ward w ON w.WardId = s.WardId
    WHERE s.Name LIKE @Term + '%'
    ORDER BY s.Name;
END
GO
