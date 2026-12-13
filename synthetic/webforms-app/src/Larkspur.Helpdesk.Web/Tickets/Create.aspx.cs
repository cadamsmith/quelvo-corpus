using System;
using System.IO;
using System.Web.UI.WebControls;
using Larkspur.Helpdesk.Web.Code;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Tickets
{
    /// <summary>
    /// A three-step wizard in one page. The text boxes keep their own values between steps; the
    /// uploaded file cannot, so it is saved under a temporary name that travels in ViewState.
    /// </summary>
    public partial class Create : HelpdeskPage
    {
        private const int MaxAttachmentBytes = 2 * 1024 * 1024;

        private string PendingFileStoredName
        {
            get { return (string)ViewState["PendingFileStoredName"]; }
            set { ViewState["PendingFileStoredName"] = value; }
        }

        private string PendingFileName
        {
            get { return (string)ViewState["PendingFileName"]; }
            set { ViewState["PendingFileName"] = value; }
        }

        private string PendingFileType
        {
            get { return (string)ViewState["PendingFileType"]; }
            set { ViewState["PendingFileType"] = value; }
        }

        private int PendingFileSize
        {
            get { return (int)(ViewState["PendingFileSize"] ?? 0); }
            set { ViewState["PendingFileSize"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // The file input needs a multipart form, and the form lives in the master page.
            Form.Enctype = "multipart/form-data";

            if (!IsPostBack)
            {
                ddlCategory.DataSource = LookupData.ActiveCategories();
                ddlCategory.DataBind();
                rblPriority.DataSource = TicketData.Priorities;
                rblPriority.DataBind();
                rblPriority.SelectedValue = "Normal";
            }
        }

        protected void btnNext1_Click(object sender, EventArgs e)
        {
            if (IsValid)
            {
                mvWizard.SetActiveView(viewDetails);
            }
        }

        protected void btnBack2_Click(object sender, EventArgs e)
        {
            mvWizard.SetActiveView(viewRequester);
        }

        protected void btnNext2_Click(object sender, EventArgs e)
        {
            if (!IsValid)
            {
                return;
            }

            if (fuAttachment.HasFile)
            {
                DeletePendingFile();
                PendingFileStoredName = Guid.NewGuid().ToString("N") + ".bin";
                PendingFileName = Path.GetFileName(fuAttachment.FileName);
                PendingFileType = fuAttachment.PostedFile.ContentType;
                PendingFileSize = fuAttachment.PostedFile.ContentLength;
                Directory.CreateDirectory(UploadFolder);
                fuAttachment.SaveAs(Path.Combine(UploadFolder, PendingFileStoredName));
            }

            litSummaryRequester.Text = txtRequesterName.Text.Trim() + " <" + txtRequesterEmail.Text.Trim() + ">";
            litSummarySubject.Text = txtSubject.Text.Trim();
            litSummaryCategory.Text = ddlCategory.SelectedItem.Text;
            litSummaryPriority.Text = rblPriority.SelectedValue;
            litSummaryDue.Text = string.IsNullOrWhiteSpace(txtDueOn.Text) ? "Not set" : txtDueOn.Text.Trim() + " 17:00";
            litSummaryAttachment.Text = PendingFileName == null ? "None" : PendingFileName + " (" + (PendingFileSize / 1024) + " KB)";
            mvWizard.SetActiveView(viewConfirm);
        }

        protected void btnBack3_Click(object sender, EventArgs e)
        {
            mvWizard.SetActiveView(viewDetails);
        }

        protected void btnCreate_Click(object sender, EventArgs e)
        {
            var due = ParseDate(txtDueOn.Text.Trim());
            var ticketId = TicketData.Insert(
                txtSubject.Text.Trim(),
                txtDescription.Text.Trim(),
                txtRequesterName.Text.Trim(),
                txtRequesterEmail.Text.Trim().ToLowerInvariant(),
                int.Parse(ddlCategory.SelectedValue),
                rblPriority.SelectedValue,
                due.HasValue ? due.Value.AddHours(17) : (DateTime?)null);

            if (PendingFileStoredName != null)
            {
                TicketData.AddAttachment(ticketId, PendingFileName, PendingFileType, PendingFileSize, PendingFileStoredName);
            }

            Session["LastTicketId"] = ticketId;
            ShowMessageAfterRedirect("Ticket " + ticketId + " created.");
            Response.Redirect("~/Tickets/Detail.aspx?id=" + ticketId);
        }

        protected void cvDueOn_ServerValidate(object source, ServerValidateEventArgs args)
        {
            var due = ParseDate(args.Value.Trim());
            args.IsValid = due.HasValue && due.Value >= DateTime.Today;
        }

        protected void cvAttachment_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = !fuAttachment.HasFile || fuAttachment.PostedFile.ContentLength <= MaxAttachmentBytes;
        }

        private string UploadFolder
        {
            get { return Server.MapPath("~/App_Data/uploads"); }
        }

        private void DeletePendingFile()
        {
            if (PendingFileStoredName == null)
            {
                return;
            }

            var path = Path.Combine(UploadFolder, PendingFileStoredName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            PendingFileStoredName = null;
            PendingFileName = null;
        }
    }
}
