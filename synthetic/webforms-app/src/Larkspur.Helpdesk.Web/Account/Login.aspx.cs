using System;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;
using Larkspur.Helpdesk.Web.Code;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Account
{
    public partial class Login : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && User.Identity.IsAuthenticated)
            {
                Response.Redirect("~/Default.aspx");
            }
        }

        protected void LoginForm_Authenticate(object sender, AuthenticateEventArgs e)
        {
            var staff = StaffData.ByUserName(LoginForm.UserName.Trim());
            if (staff == null)
            {
                e.Authenticated = false;
                return;
            }

            var hash = Security.HashPassword((string)staff["PasswordSalt"], LoginForm.Password);
            e.Authenticated = string.Equals(hash, (string)staff["PasswordHash"], StringComparison.OrdinalIgnoreCase);
            if (e.Authenticated)
            {
                // Held until LoggedIn fires, later in the same postback.
                ViewState["StaffId"] = (int)staff["StaffId"];
                ViewState["StaffName"] = (string)staff["DisplayName"];
                ViewState["Role"] = (string)staff["Role"];
            }
        }

        /// <summary>The Login control has just issued a plain ticket. Replace it with one that carries the role.</summary>
        protected void LoginForm_LoggedIn(object sender, EventArgs e)
        {
            var staffId = (int)ViewState["StaffId"];
            var role = (string)ViewState["Role"];

            var ticket = new FormsAuthenticationTicket(
                1,
                LoginForm.UserName.Trim(),
                DateTime.Now,
                DateTime.Now.Add(FormsAuthentication.Timeout),
                LoginForm.RememberMeSet,
                role == Security.LeadRole ? Security.AgentRole + "," + Security.LeadRole : Security.AgentRole,
                FormsAuthentication.FormsCookiePath);

            var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket))
            {
                HttpOnly = true,
                Path = FormsAuthentication.FormsCookiePath
            };
            if (LoginForm.RememberMeSet)
            {
                cookie.Expires = ticket.Expiration;
            }

            Response.Cookies.Remove(FormsAuthentication.FormsCookieName);
            Response.Cookies.Add(cookie);

            Session["StaffId"] = staffId;
            Session["StaffName"] = (string)ViewState["StaffName"];
            StaffData.RecordSignIn(staffId);
        }
    }
}
