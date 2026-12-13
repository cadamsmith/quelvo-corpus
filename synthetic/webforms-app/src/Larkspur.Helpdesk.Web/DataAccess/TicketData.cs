using System;
using System.Data;

namespace Larkspur.Helpdesk.Web.DataAccess
{
    public static class TicketData
    {
        public static readonly string[] Priorities = { "Low", "Normal", "High" };
        public static readonly string[] Statuses = { "New", "Open", "Waiting", "Resolved", "Closed" };

        public static DataTable Search(string status, int? categoryId, int? assignedStaffId, string text)
        {
            return Db.Procedure(
                "dbo.usp_TicketSearch",
                Db.P("@Status", string.IsNullOrEmpty(status) ? null : status),
                Db.P("@CategoryId", categoryId),
                Db.P("@AssignedStaffId", assignedStaffId),
                Db.P("@Text", string.IsNullOrWhiteSpace(text) ? null : text.Trim()));
        }

        public static DataRow Counts(int staffId)
        {
            return Db.Procedure("dbo.usp_TicketCounts", Db.P("@StaffId", staffId)).Rows[0];
        }

        public static DataSet Summary(DateTime from, DateTime to)
        {
            return Db.ProcedureSet("dbo.usp_TicketSummary", Db.P("@From", from), Db.P("@To", to));
        }

        public static DataRow Get(int ticketId)
        {
            return Db.Row(
                @"SELECT t.*, c.Name AS CategoryName, ISNULL(s.DisplayName, '') AS AssignedTo
                  FROM dbo.Ticket t
                  JOIN dbo.Category c ON c.CategoryId = t.CategoryId
                  LEFT JOIN dbo.Staff s ON s.StaffId = t.AssignedStaffId
                  WHERE t.TicketId = @TicketId",
                Db.P("@TicketId", ticketId));
        }

        public static int Insert(string subject, string description, string requesterName, string requesterEmail, int categoryId, string priority, DateTime? dueOn)
        {
            var id = Db.Scalar(
                @"INSERT INTO dbo.Ticket (Subject, Description, RequesterName, RequesterEmail, CategoryId, Priority, Status, OpenedOn, DueOn)
                  VALUES (@Subject, @Description, @RequesterName, @RequesterEmail, @CategoryId, @Priority, 'New', GETDATE(), @DueOn);
                  SELECT CAST(SCOPE_IDENTITY() AS int);",
                Db.P("@Subject", subject),
                Db.P("@Description", description),
                Db.P("@RequesterName", requesterName),
                Db.P("@RequesterEmail", requesterEmail),
                Db.P("@CategoryId", categoryId),
                Db.P("@Priority", priority),
                Db.P("@DueOn", dueOn));
            return (int)id;
        }

        public static void Update(int ticketId, string subject, int categoryId, string priority, string status, int? assignedStaffId, DateTime? dueOn)
        {
            Db.Execute(
                @"UPDATE dbo.Ticket
                  SET Subject = @Subject, CategoryId = @CategoryId, Priority = @Priority, Status = @Status,
                      AssignedStaffId = @AssignedStaffId, DueOn = @DueOn,
                      ClosedOn = CASE WHEN @Status IN ('Resolved', 'Closed') THEN ISNULL(ClosedOn, GETDATE()) ELSE NULL END
                  WHERE TicketId = @TicketId",
                Db.P("@Subject", subject),
                Db.P("@CategoryId", categoryId),
                Db.P("@Priority", priority),
                Db.P("@Status", status),
                Db.P("@AssignedStaffId", assignedStaffId),
                Db.P("@DueOn", dueOn),
                Db.P("@TicketId", ticketId));
        }

        public static void AssignTo(int ticketId, int staffId)
        {
            Db.Execute(
                "UPDATE dbo.Ticket SET AssignedStaffId = @StaffId, Status = CASE WHEN Status = 'New' THEN 'Open' ELSE Status END WHERE TicketId = @TicketId",
                Db.P("@StaffId", staffId),
                Db.P("@TicketId", ticketId));
        }

        public static DataTable Comments(int ticketId)
        {
            return Db.Table(
                @"SELECT tc.TicketCommentId, tc.Body, tc.IsInternal, tc.CreatedOn, s.DisplayName
                  FROM dbo.TicketComment tc
                  JOIN dbo.Staff s ON s.StaffId = tc.StaffId
                  WHERE tc.TicketId = @TicketId
                  ORDER BY tc.CreatedOn",
                Db.P("@TicketId", ticketId));
        }

        public static void AddComment(int ticketId, int staffId, string body, bool isInternal)
        {
            Db.Execute(
                "INSERT INTO dbo.TicketComment (TicketId, StaffId, Body, IsInternal, CreatedOn) VALUES (@TicketId, @StaffId, @Body, @IsInternal, GETDATE())",
                Db.P("@TicketId", ticketId),
                Db.P("@StaffId", staffId),
                Db.P("@Body", body),
                Db.P("@IsInternal", isInternal));
        }

        public static DataTable Attachments(int ticketId)
        {
            return Db.Table("SELECT AttachmentId, FileName, ContentType, SizeBytes, UploadedOn FROM dbo.Attachment WHERE TicketId = @TicketId ORDER BY UploadedOn", Db.P("@TicketId", ticketId));
        }

        public static DataRow Attachment(int attachmentId)
        {
            return Db.Row("SELECT * FROM dbo.Attachment WHERE AttachmentId = @AttachmentId", Db.P("@AttachmentId", attachmentId));
        }

        public static void AddAttachment(int ticketId, string fileName, string contentType, int sizeBytes, string storedName)
        {
            Db.Execute(
                "INSERT INTO dbo.Attachment (TicketId, FileName, ContentType, SizeBytes, StoredName, UploadedOn) VALUES (@TicketId, @FileName, @ContentType, @SizeBytes, @StoredName, GETDATE())",
                Db.P("@TicketId", ticketId),
                Db.P("@FileName", fileName),
                Db.P("@ContentType", contentType),
                Db.P("@SizeBytes", sizeBytes),
                Db.P("@StoredName", storedName));
        }

        public static DataTable SubjectsStartingWith(string prefix, int take)
        {
            return Db.Table(
                "SELECT TOP (@Take) Subject FROM dbo.Ticket WHERE Subject LIKE @Prefix + '%' ORDER BY OpenedOn DESC",
                Db.P("@Take", take),
                Db.P("@Prefix", prefix));
        }
    }
}
