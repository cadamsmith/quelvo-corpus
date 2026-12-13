using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using log4net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace eShopLegacyWebForms
{
    // What was left of Global.asax.cs once startup moved to Program.cs: the per-request events, as middleware.
    // The class keeps its name so the log4net logger is still called eShopLegacyWebForms.Global.
    public static class Global
    {
        private static readonly ILog _log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        private static readonly CultureInfo LegacyCulture = CultureInfo.GetCultureInfo("en-US");

        // Was Application_BeginRequest: it ran for every request, static files included.
        public static Task BeginRequest(HttpContext context, RequestDelegate next)
        {
            //set the property to our new object
            LogicalThreadContext.Properties["activityid"] = new ActivityIdHelper();

            LogicalThreadContext.Properties["requestinfo"] = new WebRequestInfo(context);

            _log.Debug("Application_BeginRequest");
            return next(context);
        }

        // Was Session_Start: track the machine name and the start time for the session inside the current session.
        // Legacy ran it only for handlers with session state, which here means pages: not static files or bundles.
        public static async Task SessionStart(HttpContext context, RequestDelegate next)
        {
            if (context.GetEndpoint()?.Metadata.GetMetadata<PageActionDescriptor>() != null)
            {
                await context.Session.LoadAsync();
                if (context.Session.GetString("MachineName") == null)
                {
                    context.Session.SetString("MachineName", Environment.MachineName);
                    // Legacy stored a DateTime and the master page printed it with the en-US culture. .NET Framework's
                    // en-US time pattern had a space before AM/PM; .NET 10's (from ICU) has a narrow no-break space
                    // (U+202F), so the pattern is spelled out.
                    context.Session.SetString("SessionStartTime", DateTime.Now.ToString("M/d/yyyy h:mm:ss tt", LegacyCulture));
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
