using System;
using System.Web.UI;
using System.Web.UI.WebControls;
using Larkspur.Helpdesk.Web.Code;

namespace Larkspur.Helpdesk.Web
{
    public partial class SiteMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            litVersion.Text = typeof(SiteMaster).Assembly.GetName().Version.ToString(3);
            litServerTime.Text = DateTime.Now.ToString("HH:mm");

            // The Categories link is inside the LoginView template, so it has to be found, not referenced.
            var adminLink = LoginView1.FindControl("lnkAdmin") as HyperLink;
            if (adminLink != null)
            {
                adminLink.Visible = Page.User.IsInRole(Security.LeadRole);
            }

            var pending = Session["PendingMessage"] as string;
            if (pending != null)
            {
                Session.Remove("PendingMessage");
                ShowMessage(pending, false);
            }
        }

        public void ShowMessage(string text, bool isError)
        {
            lblMessage.Text = Server.HtmlEncode(text);
            lblMessage.CssClass = isError ? "message error" : "message";
            lblMessage.Visible = true;
        }

        protected void LoginStatus1_LoggingOut(object sender, LoginCancelEventArgs e)
        {
            Session.Abandon();
        }
    }
}
