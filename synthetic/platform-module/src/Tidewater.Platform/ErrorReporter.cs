using System;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Web;

namespace Tidewater.Platform
{
    /// <summary>Sends unhandled errors to the central error service. Never throws.</summary>
    public static class ErrorReporter
    {
        public static void Report(Exception exception, string note)
        {
            if (exception == null)
            {
                return;
            }

            Trace.TraceError("Tidewater.Platform: {0}: {1}", note, exception);

            var serviceUrl = PlatformConfig.ErrorServiceUrl;
            if (string.IsNullOrEmpty(serviceUrl))
            {
                return;
            }

            try
            {
                var context = HttpContext.Current;
                var form = new NameValueCollection
                {
                    { "application", PlatformConfig.ApplicationCode },
                    { "machine", Environment.MachineName },
                    { "note", note ?? string.Empty },
                    { "type", exception.GetType().FullName },
                    { "message", exception.Message },
                    { "detail", exception.ToString() },
                    { "url", context != null ? context.Request.RawUrl : string.Empty },
                    { "user", context != null && context.User != null ? context.User.Identity.Name : string.Empty }
                };
                ServiceCaller.PostForm(serviceUrl + "/errors", form);
            }
            catch (Exception reportingFailure)
            {
                Trace.TraceError("Tidewater.Platform: could not report an error: {0}", reportingFailure.Message);
            }
        }
    }
}
