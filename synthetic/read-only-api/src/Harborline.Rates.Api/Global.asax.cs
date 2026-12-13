using System;
using System.Diagnostics;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;

namespace Harborline.Rates.Api
{
    public class WebApiApplication : HttpApplication
    {
        protected void Application_Start()
        {
            // The API versions are MVC areas; each area registration maps its own Web API routes.
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            var error = Server.GetLastError();
            if (error != null)
            {
                Trace.TraceError("Unhandled error for {0}: {1}", Request.RawUrl, error);
            }
        }
    }
}
