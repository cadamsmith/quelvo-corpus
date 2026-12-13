using System;
using System.Web.UI;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Code
{
    /// <summary>Base class for every page behind sign-in.</summary>
    public class HelpdeskPage : Page
    {
        /// <summary>The signed-in member of staff. Kept in session; looked up again if the session was lost.</summary>
        protected int CurrentStaffId
        {
            get
            {
                if (Session["StaffId"] == null)
                {
                    var staff = StaffData.ByUserName(User.Identity.Name);
                    if (staff == null)
                    {
                        Response.Redirect("~/Account/Login.aspx", true);
                    }

                    Session["StaffId"] = (int)staff["StaffId"];
                    Session["StaffName"] = (string)staff["DisplayName"];
                }

                return (int)Session["StaffId"];
            }
        }

        protected bool IsLead
        {
            get { return User.IsInRole(Security.LeadRole); }
        }

        protected void ShowMessage(string text, bool isError = false)
        {
            var master = Master as SiteMaster;
            if (master != null)
            {
                master.ShowMessage(text, isError);
            }
        }

        /// <summary>Shows the message on the next page, after a redirect.</summary>
        protected void ShowMessageAfterRedirect(string text)
        {
            Session["PendingMessage"] = text;
        }

        protected static DateTime? ParseDate(string text)
        {
            DateTime parsed;
            return DateTime.TryParseExact(text, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out parsed)
                ? parsed
                : (DateTime?)null;
        }

        protected override void OnPreInit(EventArgs e)
        {
            base.OnPreInit(e);
            // Touch the property so a lost session is repaired before any control binds.
            var unused = CurrentStaffId;
        }
    }
}
