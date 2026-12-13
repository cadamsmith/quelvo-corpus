using System;
using System.Data;
using System.Linq;
using System.Text;
using Larkspur.Helpdesk.Web.Code;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Reports
{
    public partial class Summary : HelpdeskPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                txtFrom.Text = DateTime.Today.AddDays(-30).ToString("dd/MM/yyyy");
                txtTo.Text = DateTime.Today.ToString("dd/MM/yyyy");
                Bind();
            }
        }

        protected void btnRun_Click(object sender, EventArgs e)
        {
            Bind();
        }

        /// <summary>Writes the CSV straight into the response in place of the page.</summary>
        protected void btnExport_Click(object sender, EventArgs e)
        {
            var set = Load();
            if (set == null)
            {
                return;
            }

            var csv = new StringBuilder();
            foreach (DataTable table in set.Tables)
            {
                csv.AppendLine(string.Join(",", table.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));
                foreach (DataRow row in table.Rows)
                {
                    csv.AppendLine(string.Join(",", row.ItemArray.Select(v => "\"" + Convert.ToString(v).Replace("\"", "\"\"") + "\"")));
                }

                csv.AppendLine();
            }

            Response.Clear();
            Response.ContentType = "text/csv";
            Response.AddHeader("Content-Disposition", "attachment; filename=helpdesk-summary-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv");
            Response.Write(csv.ToString());
            Response.End();
        }

        private void Bind()
        {
            var set = Load();
            if (set == null)
            {
                return;
            }

            gvByCategory.DataSource = set.Tables[0];
            gvByCategory.DataBind();
            gvByAssignee.DataSource = set.Tables.Count > 1 ? set.Tables[1] : null;
            gvByAssignee.DataBind();
        }

        private DataSet Load()
        {
            var from = ParseDate(txtFrom.Text.Trim());
            var to = ParseDate(txtTo.Text.Trim());
            if (!from.HasValue || !to.HasValue || to < from)
            {
                ShowMessage("Enter both dates as dd/mm/yyyy, with the first no later than the second.", true);
                return null;
            }

            lblRange.Text = "Tickets opened from " + from.Value.ToString("d MMMM yyyy") + " to " + to.Value.ToString("d MMMM yyyy") + ".";
            return TicketData.Summary(from.Value, to.Value.AddDays(1));
        }
    }
}
