using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace eShopLegacyWebForms
{
    // Legacy's Web.config sets no <customErrors>, so ASP.NET used its default, RemoteOnly: a local request got the
    // detailed error page (the "yellow screen", titled with the exception's message), a remote one a generic page.
    // Both were 500s. This handler keeps that split and that title.
    public static class LegacyErrorPage
    {
        public static async Task Write(HttpContext context)
        {
            var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "text/html; charset=utf-8";

            if (error == null || !IsLocal(context))
            {
                await context.Response.WriteAsync(
                    "<!DOCTYPE html>\n<html>\n<head>\n<title>Runtime Error</title>\n</head>\n<body>\n" +
                    "<h1>Server Error in '/' Application.</h1>\n<h2><i>Runtime Error</i></h2>\n" +
                    "<p>An application error occurred on the server.</p>\n</body>\n</html>\n");
                return;
            }

            // Web Forms wrapped a page's exception in HttpUnhandledException; the yellow screen showed the innermost one.
            var shown = error.GetBaseException();
            var message = WebUtility.HtmlEncode(shown.Message);
            await context.Response.WriteAsync(
                "<!DOCTYPE html>\n<html>\n<head>\n<title>" + message + "</title>\n</head>\n<body>\n" +
                "<h1>Server Error in '/' Application.</h1>\n<h2><i>" + message + "</i></h2>\n" +
                "<p><b>Exception Details:</b> " + WebUtility.HtmlEncode(shown.GetType().FullName) + ": " + message + "</p>\n" +
                "<p><b>Stack Trace:</b></p>\n<pre>" + WebUtility.HtmlEncode(error.ToString()) + "</pre>\n</body>\n</html>\n");
        }

        // HttpRequest.IsLocal: the client is on this machine.
        private static bool IsLocal(HttpContext context)
        {
            var remote = context.Connection.RemoteIpAddress;
            return remote != null && (IPAddress.IsLoopback(remote) || remote.Equals(context.Connection.LocalIpAddress));
        }
    }
}
