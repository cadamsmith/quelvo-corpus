using System;
using System.Data;
using System.Web.UI.WebControls;
using Larkspur.Helpdesk.Web.Code;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web
{
    public partial class _Default : HelpdeskPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                lblWelcome.Text = "Hello, " + Server.HtmlEncode((string)Session["StaffName"]);
                BindCounts();

                var mine = new DataView(TicketData.Search("Active", null, CurrentStaffId, null))
                {
                    RowFilter = "Status <> 'Resolved'",
                    Sort = "IsOverdue DESC, OpenedOn ASC"
                };
                gvMine.DataSource = mine;
                gvMine.DataBind();
            }
        }

        protected void tmrRefresh_Tick(object sender, EventArgs e)
        {
            BindCounts();
            upCounts.Update();
        }

        protected void gvMine_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow && Convert.ToInt32(((DataRowView)e.Row.DataItem)["IsOverdue"]) == 1)
            {
                e.Row.CssClass = "overdue";
            }
        }

        private void BindCounts()
        {
            summary.Bind(CurrentStaffId);
            lblRefreshed.Text = DateTime.Now.ToString("HH:mm:ss");
        }
    }
}
