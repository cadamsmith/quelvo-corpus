using System;
using System.Linq;
using System.Security.Principal;
using System.Web;
using System.Web.Security;

namespace Tidewater.Platform
{
    /// <summary>
    /// Registered in the Web.config of every Tidewater application. It signs the user on through the
    /// central sign-on site, looks up their roles over HTTP, and reports unhandled errors.
    /// </summary>
    public class PlatformModule : IHttpModule
    {
        public void Init(HttpApplication application)
        {
            application.AuthenticateRequest += OnAuthenticateRequest;
            application.PostAuthenticateRequest += OnPostAuthenticateRequest;
            application.EndRequest += OnEndRequest;
            application.Error += OnError;
        }

        public void Dispose()
        {
        }

        private static void OnAuthenticateRequest(object sender, EventArgs e)
        {
            if (!PlatformConfig.Enabled)
            {
                return;
            }

            var context = ((HttpApplication)sender).Context;
            var request = context.Request;

            if (IsAnonymousPath(request.Path))
            {
                return;
            }

            var ticket = request.QueryString[SignOnClient.TicketParameter];
            if (!string.IsNullOrEmpty(ticket))
            {
                var serviceUrl = SignOnClient.ServiceUrl(request);
                var userName = SignOnClient.Validate(ticket, serviceUrl);
                if (userName != null)
                {
                    FormsAuthentication.SetAuthCookie(userName, false);
                    RolesClient.Forget(userName);
                    context.Response.Redirect(serviceUrl, false);
                    context.ApplicationInstance.CompleteRequest();
                    return;
                }
            }

            if (context.User == null || !context.User.Identity.IsAuthenticated)
            {
                if (IsAjax(request))
                {
                    // Script callers cannot follow a redirect to the sign-on page.
                    context.Response.StatusCode = 401;
                    context.Response.SuppressFormsAuthenticationRedirect = true;
                    context.ApplicationInstance.CompleteRequest();
                    return;
                }

                context.Response.Redirect(SignOnClient.LoginUrl(request.Url.AbsoluteUri), false);
                context.ApplicationInstance.CompleteRequest();
            }
        }

        private static void OnPostAuthenticateRequest(object sender, EventArgs e)
        {
            if (!PlatformConfig.Enabled)
            {
                return;
            }

            var context = ((HttpApplication)sender).Context;
            if (context.User == null || !context.User.Identity.IsAuthenticated)
            {
                return;
            }

            var info = RolesClient.Lookup(context.User.Identity.Name);
            context.Items[PlatformUser.ItemsKey] = info;
            context.User = new GenericPrincipal(context.User.Identity, info.Roles);
        }

        private static void OnEndRequest(object sender, EventArgs e)
        {
            var context = ((HttpApplication)sender).Context;
            if (!context.Response.HeadersWritten)
            {
                context.Response.Headers["X-Tidewater-Platform"] = "2.3";
            }
        }

        private static void OnError(object sender, EventArgs e)
        {
            var context = ((HttpApplication)sender).Context;
            var error = context.Server.GetLastError();
            var httpError = error as HttpException;
            if (httpError != null && httpError.GetHttpCode() == 404)
            {
                return;
            }

            ErrorReporter.Report(error, "Unhandled error");
        }

        private static bool IsAnonymousPath(string path)
        {
            return PlatformConfig.AnonymousPaths.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsAjax(HttpRequest request)
        {
            return string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        }
    }
}
