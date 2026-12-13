-- Harborline Rates: stored procedures. The *_Json procedures build the response body themselves
-- and return it as one nvarchar(max) value; the API hands that string straight to the caller.
GO
CREATE PROCEDURE dbo.usp_PortList
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.PortCode, p.PortName, p.CountryCode, p.Region
    FROM dbo.Port p
    WHERE p.IsActive = 1
    ORDER BY p.PortName;
END
GO
CREATE PROCEDURE dbo.usp_TariffsByLane_Json
    @OriginPort      varchar(5),
    @DestinationPort varchar(5),
    @AsOf            date = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @AsOf = ISNULL(@AsOf, CAST(GETDATE() AS date));

    SELECT (
        SELECT t.TariffId        AS tariffId,
               t.OriginPort      AS origin,
               t.DestinationPort AS destination,
               t.ContainerCode   AS [container.code],
               c.Description     AS [container.description],
               c.IsRefrigerated  AS [container.refrigerated],
               t.BaseRate        AS baseRate,
               t.CurrencyCode    AS currency,
               t.TransitDays     AS transitDays,
               t.EffectiveFrom   AS effectiveFrom,
               t.EffectiveTo     AS effectiveTo
        FROM dbo.Tariff t
        JOIN dbo.ContainerType c ON c.ContainerCode = t.ContainerCode
        WHERE t.OriginPort = @OriginPort
          AND t.DestinationPort = @DestinationPort
          AND t.EffectiveFrom <= @AsOf
          AND (t.EffectiveTo IS NULL OR t.EffectiveTo >= @AsOf)
        ORDER BY t.ContainerCode
        FOR JSON PATH, INCLUDE_NULL_VALUES
    ) AS Body;
END
GO
CREATE PROCEDURE dbo.usp_TariffDetail_Json
    @TariffId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT (
        SELECT t.TariffId        AS tariffId,
               t.OriginPort      AS origin,
               o.PortName        AS originName,
               t.DestinationPort AS destination,
               d.PortName        AS destinationName,
               t.ContainerCode   AS container,
               t.BaseRate        AS baseRate,
               t.CurrencyCode    AS currency,
               t.TransitDays     AS transitDays,
               (SELECT s.SurchargeCode AS code, s.Description AS description, s.Amount AS amount,
                       s.IsPercentage AS isPercentage
                FROM dbo.Surcharge s
                WHERE s.PortCode IN (t.OriginPort, t.DestinationPort)
                  AND s.EffectiveFrom <= CAST(GETDATE() AS date)
                  AND (s.EffectiveTo IS NULL OR s.EffectiveTo >= CAST(GETDATE() AS date))
                ORDER BY s.SurchargeCode
                FOR JSON PATH) AS surcharges
        FROM dbo.Tariff t
        JOIN dbo.Port o ON o.PortCode = t.OriginPort
        JOIN dbo.Port d ON d.PortCode = t.DestinationPort
        WHERE t.TariffId = @TariffId
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
    ) AS Body;
END
GO
CREATE PROCEDURE dbo.usp_SurchargesForPort
    @PortCode varchar(5)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.SurchargeCode, s.Description, s.Amount, s.CurrencyCode, s.IsPercentage, s.EffectiveFrom, s.EffectiveTo
    FROM dbo.Surcharge s
    WHERE s.PortCode = @PortCode
    ORDER BY s.SurchargeCode, s.EffectiveFrom;
END
GO
CREATE PROCEDURE dbo.usp_SailingsForLane
    @OriginPort      varchar(5),
    @DestinationPort varchar(5),
    @FromDate        datetime
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.SailingId, s.VesselName, s.VoyageNumber, s.DepartsOn, s.ArrivesOn, s.CutoffOn,
           DATEDIFF(day, s.DepartsOn, s.ArrivesOn) AS TransitDays
    FROM dbo.Sailing s
    WHERE s.OriginPort = @OriginPort
      AND s.DestinationPort = @DestinationPort
      AND s.DepartsOn >= @FromDate
    ORDER BY s.DepartsOn;
END
GO
CREATE PROCEDURE dbo.usp_QuoteForLane_Json
    @OriginPort      varchar(5),
    @DestinationPort varchar(5),
    @ContainerCode   varchar(6),
    @Quantity        int,
    @ClientCode      varchar(12) = NULL,
    @Region          varchar(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Discount decimal(5, 2) = ISNULL((
        SELECT cd.DiscountPercent FROM dbo.ClientDiscount cd
        WHERE cd.ClientCode = @ClientCode AND cd.Region = @Region), 0);

    SELECT (
        SELECT TOP (1)
               t.TariffId                                    AS tariffId,
               @Quantity                                     AS quantity,
               t.BaseRate                                    AS unitRate,
               t.CurrencyCode                                AS currency,
               @Discount                                     AS discountPercent,
               CAST(t.BaseRate * @Quantity AS decimal(14,2)) AS subtotal,
               CAST(t.BaseRate * @Quantity * (1 - @Discount / 100.0) AS decimal(14,2)) AS total,
               t.TransitDays                                 AS transitDays,
               @ClientCode                                   AS client
        FROM dbo.Tariff t
        WHERE t.OriginPort = @OriginPort
          AND t.DestinationPort = @DestinationPort
          AND t.ContainerCode = @ContainerCode
          AND t.EffectiveFrom <= @Today
          AND (t.EffectiveTo IS NULL OR t.EffectiveTo >= @Today)
        ORDER BY t.EffectiveFrom DESC
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES
    ) AS Body;
END
GO
