using System;
using System.Diagnostics;
using System.Security.Principal;
using System.Web;
using System.Web.Security;

namespace Larkspur.Helpdesk.Web
{
    public class Global : HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            Application["StartedOn"] = DateTime.Now;
        }

        protected void Session_Start(object sender, EventArgs e)
        {
            Session["StartedOn"] = DateTime.Now;
        }

        /// <summary>The role is stored in the sign-in ticket; this turns it back into a principal on each request.</summary>
        protected void Application_AuthenticateRequest(object sender, EventArgs e)
        {
            var cookie = Request.Cookies[FormsAuthentication.FormsCookieName];
            if (cookie == null || string.IsNullOrEmpty(cookie.Value))
            {
                return;
            }

            FormsAuthenticationTicket ticket;
            try
            {
                ticket = FormsAuthentication.Decrypt(cookie.Value);
            }
            catch (Exception)
            {
                return;
            }

            if (ticket == null || ticket.Expired)
            {
                return;
            }

            Context.User = new GenericPrincipal(new FormsIdentity(ticket), ticket.UserData.Split(','));
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            var error = Server.GetLastError();
            if (error != null)
            {
                Trace.TraceError("Helpdesk error at {0}: {1}", Request.RawUrl, error.GetBaseException());
            }
        }
    }
}
