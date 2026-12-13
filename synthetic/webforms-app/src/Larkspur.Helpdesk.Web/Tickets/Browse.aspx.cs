using System;
using System.Data;
using System.Web.Services;
using System.Web.UI.WebControls;
using Larkspur.Helpdesk.Web.Code;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Tickets
{
    public partial class Browse : HelpdeskPage
    {
        /// <summary>The grid's sort column, carried between postbacks in ViewState.</summary>
        private string SortExpression
        {
            get { return (string)(ViewState["SortExpression"] ?? "OpenedOn"); }
            set { ViewState["SortExpression"] = value; }
        }

        private string SortDirectionText
        {
            get { return (string)(ViewState["SortDirection"] ?? "DESC"); }
            set { ViewState["SortDirection"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            ddlStatus.Items.Add(new ListItem("Active (not closed)", "Active"));
            ddlStatus.Items.Add(new ListItem("Any status", string.Empty));
            foreach (var status in TicketData.Statuses)
            {
                ddlStatus.Items.Add(new ListItem(status, status));
            }

            ddlCategory.DataSource = LookupData.ActiveCategories();
            ddlCategory.DataBind();
            ddlAssignee.DataSource = LookupData.ActiveStaff();
            ddlAssignee.DataBind();

            // Links from the home page preselect a filter.
            var status0 = Request.QueryString["status"];
            if (status0 != null && ddlStatus.Items.FindByValue(status0) != null)
            {
                ddlStatus.SelectedValue = status0;
            }

            var assignee = Request.QueryString["assignee"];
            if (assignee == "me")
            {
                assignee = CurrentStaffId.ToString();
            }

            if (assignee != null && ddlAssignee.Items.FindByValue(assignee) != null)
            {
                ddlAssignee.SelectedValue = assignee;
            }

            BindGrid();
        }

        protected void Filter_Changed(object sender, EventArgs e)
        {
            gvTickets.PageIndex = 0;
            BindGrid();
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            gvTickets.PageIndex = 0;
            BindGrid();
        }

        protected void btnClear_Click(object sender, EventArgs e)
        {
            ddlStatus.SelectedIndex = 0;
            ddlCategory.SelectedIndex = 0;
            ddlAssignee.SelectedIndex = 0;
            txtSearch.Text = string.Empty;
            SortExpression = "OpenedOn";
            SortDirectionText = "DESC";
            gvTickets.PageIndex = 0;
            BindGrid();
        }

        protected void gvTickets_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvTickets.PageIndex = e.NewPageIndex;
            BindGrid();
        }

        protected void gvTickets_Sorting(object sender, GridViewSortEventArgs e)
        {
            if (SortExpression == e.SortExpression)
            {
                SortDirectionText = SortDirectionText == "ASC" ? "DESC" : "ASC";
            }
            else
            {
                SortExpression = e.SortExpression;
                SortDirectionText = "ASC";
            }

            BindGrid();
        }

        protected void gvTickets_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "AssignToMe")
            {
                return;
            }

            var ticketId = Convert.ToInt32(e.CommandArgument);
            TicketData.AssignTo(ticketId, CurrentStaffId);
            ShowMessage("Ticket " + ticketId + " is now assigned to you.");
            BindGrid();
        }

        protected void gvTickets_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            var row = (DataRowView)e.Row.DataItem;
            if (Convert.ToInt32(row["IsOverdue"]) == 1)
            {
                e.Row.CssClass = "overdue";
            }
            else if ((string)row["Status"] == "Closed")
            {
                e.Row.CssClass = "closed";
            }
        }

        /// <summary>Called from script on the page through PageMethods.</summary>
        [WebMethod]
        public static int OpenCount()
        {
            return TicketData.Search("Active", null, null, null).Rows.Count;
        }

        private void BindGrid()
        {
            int parsed;
            int? categoryId = int.TryParse(ddlCategory.SelectedValue, out parsed) ? parsed : (int?)null;
            int? assigneeId = int.TryParse(ddlAssignee.SelectedValue, out parsed) ? parsed : (int?)null;

            var table = TicketData.Search(ddlStatus.SelectedValue, categoryId, assigneeId, txtSearch.Text);
            var view = new DataView(table) { Sort = SortExpression + " " + SortDirectionText };

            gvTickets.DataSource = view;
            gvTickets.DataBind();
            lblCount.Text = table.Rows.Count == 1 ? "1 ticket" : table.Rows.Count + " tickets";
        }
    }
}
