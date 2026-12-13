-- FenwickPermits: stored procedures imported into the PermitsModel model.
SET NOCOUNT ON;
GO

CREATE PROCEDURE dbo.usp_PermitQueue
    @Status VARCHAR(16)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.PermitId, p.PermitNumber, t.Name AS TypeName, a.FullName AS ApplicantName, x.Reference AS ParcelReference,
           p.Status, p.SubmittedOn, DATEDIFF(DAY, p.SubmittedOn, GETDATE()) AS DaysWaiting
    FROM dbo.Permit p
    JOIN dbo.PermitType t ON t.PermitTypeId = p.PermitTypeId
    JOIN dbo.Applicant a ON a.ApplicantId = p.ApplicantId
    JOIN dbo.Parcel x ON x.ParcelId = p.ParcelId
    WHERE @Status IS NULL OR p.Status = @Status
    ORDER BY p.SubmittedOn;
END
GO

CREATE PROCEDURE dbo.usp_NextPermitNumber
    @Prefix VARCHAR(10),
    @PermitNumber VARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @PermitNumber = @Prefix + '-' + RIGHT('000000' + CAST(NEXT VALUE FOR dbo.PermitNumberSequence AS VARCHAR(6)), 6);
END
GO

CREATE PROCEDURE dbo.usp_FeesDue
    @AsOf DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT f.FeeId, p.PermitNumber, a.FullName AS ApplicantName, f.FeeCode, f.Amount,
           ISNULL(SUM(y.Amount), 0) AS Paid, f.Amount - ISNULL(SUM(y.Amount), 0) AS Outstanding, f.RaisedOn
    FROM dbo.Fee f
    JOIN dbo.Permit p ON p.PermitId = f.PermitId
    JOIN dbo.Applicant a ON a.ApplicantId = p.ApplicantId
    LEFT JOIN dbo.Payment y ON y.FeeId = f.FeeId AND y.PaidOn <= @AsOf
    WHERE f.IsWaived = 0 AND f.RaisedOn <= @AsOf
    GROUP BY f.FeeId, p.PermitNumber, a.FullName, f.FeeCode, f.Amount, f.RaisedOn
    HAVING f.Amount - ISNULL(SUM(y.Amount), 0) > 0
    ORDER BY f.RaisedOn;
END
GO

CREATE PROCEDURE dbo.usp_RecalculateFees
    @PermitId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE f SET f.Amount = t.BaseFee
    FROM dbo.Fee f
    JOIN dbo.Permit p ON p.PermitId = f.PermitId
    JOIN dbo.PermitType t ON t.PermitTypeId = p.PermitTypeId
    WHERE f.PermitId = @PermitId AND f.FeeCode = 'BASE' AND f.IsWaived = 0;
END
GO
