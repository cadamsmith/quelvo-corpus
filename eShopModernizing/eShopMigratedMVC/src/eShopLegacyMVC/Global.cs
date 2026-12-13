using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using log4net;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace eShopLegacyMVC
{
    // What was left of Global.asax.cs once startup moved to Program.cs: the per-request events, as middleware.
    // The class keeps its name so the log4net logger is still called eShopLegacyMVC.MvcApplication.
    public static class MvcApplication
    {
        private static readonly ILog _log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static readonly CultureInfo LegacyCulture = CultureInfo.GetCultureInfo("en-US");

        // Was Application_BeginRequest.
        public static Task BeginRequest(HttpContext context, RequestDelegate next)
        {
            //set the property to our new object
            LogicalThreadContext.Properties["activityid"] = new ActivityIdHelper();

            LogicalThreadContext.Properties["requestinfo"] = new WebRequestInfo(context);

            _log.Debug("WebApplication_BeginRequest");
            return next(context);
        }

        // Was Session_Start: track the machine name and the start time for the session inside the current session.
        // Legacy ran it only for handlers that use session state, which here means MVC controllers, not Web API ones.
        // Nor the status code page (MIGRATION-LOG entry 24): legacy's 404 page for a URL no controller matched came
        // from ASP.NET, before any handler, so it started no session.
        public static async Task SessionStart(HttpContext context, RequestDelegate next)
        {
            var action = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
            if (action != null && typeof(Controller).IsAssignableFrom(action.ControllerTypeInfo)
                && context.Features.Get<IStatusCodeReExecuteFeature>() == null)
            {
                await context.Session.LoadAsync();
                if (context.Session.GetString("MachineName") == null)
                {
                    context.Session.SetString("MachineName", Environment.MachineName);
                    // Legacy stored a DateTime and the layout printed it with the en-US culture.
                    context.Session.SetString("SessionStartTime", DateTime.Now.ToString(LegacyCulture));
                }
            }
            await next(context);
        }
    }

    public class ActivityIdHelper
    {
        public override string ToString()
        {
            if (Trace.CorrelationManager.ActivityId == Guid.Empty)
            {
                Trace.CorrelationManager.ActivityId = Guid.NewGuid();
            }

            return Trace.CorrelationManager.ActivityId.ToString();
        }
    }

    // Read HttpContext.Current; now holds the request it was made for.
    public class WebRequestInfo
    {
        private readonly HttpContext context;

        public WebRequestInfo(HttpContext context)
        {
            this.context = context;
        }

        public override string ToString()
        {
            return context?.Features.Get<IHttpRequestFeature>()?.RawTarget + ", " + context?.Request?.Headers.UserAgent;
        }
    }
}
