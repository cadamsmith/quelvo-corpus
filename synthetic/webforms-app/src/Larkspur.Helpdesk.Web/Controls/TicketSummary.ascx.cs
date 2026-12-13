using System;
using System.Web.UI;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Controls
{
    public partial class TicketSummary : UserControl
    {
        /// <summary>Loads the four counts for the given member of staff and shows them.</summary>
        public void Bind(int staffId)
        {
            var counts = TicketData.Counts(staffId);
            lnkNew.Text = counts["NewCount"] + " new";
            lnkUnassigned.Text = counts["UnassignedCount"] + " unassigned";
            lnkMine.Text = counts["MineCount"] + " assigned to me";
            lnkOverdue.Text = counts["OverdueCount"] + " overdue";
            lnkOverdue.Visible = Convert.ToInt32(counts["OverdueCount"]) > 0;
        }
    }
}
