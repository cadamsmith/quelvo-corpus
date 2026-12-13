using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Web.Http.Filters;

namespace Harborline.Rates.Api.Infrastructure
{
    /// <summary>Turns database failures into a 503 with a plain-text reason; everything else stays a 500.</summary>
    public class ApiExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext context)
        {
            Trace.TraceError("API error in {0}: {1}", context.ActionContext.ActionDescriptor.ActionName, context.Exception);

            if (context.Exception is SqlException || context.Exception is EntityException)
            {
                context.Response = context.Request.CreateResponse(HttpStatusCode.ServiceUnavailable, "The rates database is not available.");
            }
        }
    }
}
