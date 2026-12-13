using System.IO;
using System.Web;
using System.Web.SessionState;
using Larkspur.Helpdesk.Web.DataAccess;

namespace Larkspur.Helpdesk.Web.Handlers
{
    /// <summary>Streams a stored attachment. Files live under App_Data, which IIS never serves directly.</summary>
    public class Attachment : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable
        {
            get { return false; }
        }

        public void ProcessRequest(HttpContext context)
        {
            int id;
            if (!context.User.Identity.IsAuthenticated || !int.TryParse(context.Request.QueryString["id"], out id))
            {
                context.Response.StatusCode = 404;
                return;
            }

            var attachment = TicketData.Attachment(id);
            if (attachment == null)
            {
                context.Response.StatusCode = 404;
                return;
            }

            var path = Path.Combine(context.Server.MapPath("~/App_Data/uploads"), (string)attachment["StoredName"]);
            if (!File.Exists(path))
            {
                context.Response.StatusCode = 404;
                return;
            }

            context.Response.ContentType = (string)attachment["ContentType"];
            context.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + ((string)attachment["FileName"]).Replace("\"", string.Empty) + "\"");
            context.Response.AddHeader("Content-Length", attachment["SizeBytes"].ToString());
            context.Response.TransmitFile(path);
        }
    }
}
