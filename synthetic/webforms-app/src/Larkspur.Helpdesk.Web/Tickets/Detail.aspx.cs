using System;
using System.Data;
using System.Web.UI.WebControls;
using Larkspur.Helpdesk.Web.Code;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Tickets
{
    public partial class Detail : HelpdeskPage
    {
        /// <summary>Read from the query string on first load, then kept in ViewState so postbacks do not depend on the URL.</summary>
        private int TicketId
        {
            get { return (int)ViewState["TicketId"]; }
            set { ViewState["TicketId"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            int id;
            if (!int.TryParse(Request.QueryString["id"], out id))
            {
                Response.Redirect("~/Tickets/Browse.aspx", true);
            }

            TicketId = id;

            ddlCategory.DataSource = LookupData.ActiveCategories();
            ddlCategory.DataBind();
            ddlAssignee.DataSource = LookupData.ActiveStaff();
            ddlAssignee.DataBind();
            ddlPriority.DataSource = TicketData.Priorities;
            ddlPriority.DataBind();
            ddlStatus.DataSource = TicketData.Statuses;
            ddlStatus.DataBind();

            if (!BindTicket())
            {
                ShowMessageAfterRedirect("That ticket does not exist.");
                Response.Redirect("~/Tickets/Browse.aspx", true);
            }

            BindComments();
            BindAttachments();
            Session["LastTicketId"] = id;
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!IsValid)
            {
                return;
            }

            // Only a lead may close a ticket or take it away from somebody else.
            var current = TicketData.Get(TicketId);
            var newAssignee = string.IsNullOrEmpty(ddlAssignee.SelectedValue) ? (int?)null : int.Parse(ddlAssignee.SelectedValue);
            var oldAssignee = current["AssignedStaffId"] == DBNull.Value ? (int?)null : (int)current["AssignedStaffId"];
            if (!IsLead)
            {
                if (ddlStatus.SelectedValue == "Closed" && (string)current["Status"] != "Closed")
                {
                    ShowMessage("Only a lead can close a ticket. Mark it Resolved instead.", true);
                    return;
                }

                if (oldAssignee.HasValue && oldAssignee != CurrentStaffId && newAssignee != oldAssignee)
                {
                    ShowMessage("Only a lead can reassign somebody else's ticket.", true);
                    return;
                }
            }

            var due = ParseDate(txtDueOn.Text.Trim());
            TicketData.Update(
                TicketId,
                txtSubject.Text.Trim(),
                int.Parse(ddlCategory.SelectedValue),
                ddlPriority.SelectedValue,
                ddlStatus.SelectedValue,
                newAssignee,
                due.HasValue ? due.Value.AddHours(17) : (DateTime?)null);

            if ((string)current["Status"] != ddlStatus.SelectedValue)
            {
                TicketData.AddComment(TicketId, CurrentStaffId, "Status changed from " + current["Status"] + " to " + ddlStatus.SelectedValue + ".", true);
                BindComments();
            }

            BindTicket();
            ShowMessage("Saved.");
        }

        protected void btnAssignToMe_Click(object sender, EventArgs e)
        {
            TicketData.AssignTo(TicketId, CurrentStaffId);
            BindTicket();
            ShowMessage("The ticket is assigned to you.");
        }

        protected void btnAddComment_Click(object sender, EventArgs e)
        {
            if (!IsValid)
            {
                return;
            }

            TicketData.AddComment(TicketId, CurrentStaffId, txtComment.Text.Trim(), chkInternal.Checked);
            txtComment.Text = string.Empty;
            chkInternal.Checked = false;
            BindComments();
        }

        protected void cvDueOn_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = ParseDate(args.Value.Trim()).HasValue;
        }

        private bool BindTicket()
        {
            var ticket = TicketData.Get(TicketId);
            if (ticket == null)
            {
                return false;
            }

            Title = "Ticket " + TicketId;
            litTicketId.Text = TicketId.ToString();
            litRequester.Text = ticket["RequesterName"] + " <" + ticket["RequesterEmail"] + ">";
            litOpened.Text = ((DateTime)ticket["OpenedOn"]).ToString("dd/MM/yyyy HH:mm");
            litDescription.Text = (string)ticket["Description"];
            txtSubject.Text = (string)ticket["Subject"];
            txtDueOn.Text = ticket["DueOn"] == DBNull.Value ? string.Empty : ((DateTime)ticket["DueOn"]).ToString("dd/MM/yyyy");

            Select(ddlCategory, ticket["CategoryId"].ToString(), (string)ticket["CategoryName"]);
            Select(ddlPriority, (string)ticket["Priority"], null);
            Select(ddlStatus, (string)ticket["Status"], null);
            Select(ddlAssignee, ticket["AssignedStaffId"] == DBNull.Value ? string.Empty : ticket["AssignedStaffId"].ToString(), (string)ticket["AssignedTo"]);

            btnAssignToMe.Visible = ticket["AssignedStaffId"] == DBNull.Value;
            return true;
        }

        /// <summary>Selects a value, adding it first when the list no longer offers it (a withdrawn category, a leaver).</summary>
        private static void Select(ListControl list, string value, string textIfMissing)
        {
            if (list.Items.FindByValue(value) == null && textIfMissing != null)
            {
                list.Items.Add(new ListItem(textIfMissing + " (inactive)", value));
            }

            list.ClearSelection();
            var item = list.Items.FindByValue(value);
            if (item != null)
            {
                item.Selected = true;
            }
        }

        private void BindComments()
        {
            rptComments.DataSource = TicketData.Comments(TicketId);
            rptComments.DataBind();
        }

        private void BindAttachments()
        {
            DataTable attachments = TicketData.Attachments(TicketId);
            rptAttachments.DataSource = attachments;
            rptAttachments.DataBind();
            rptAttachments.Visible = attachments.Rows.Count > 0;
            pnlNoAttachments.Visible = attachments.Rows.Count == 0;
        }
    }
}
