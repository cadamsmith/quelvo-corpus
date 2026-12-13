using System;
using System.Web.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Pinecrest.Bookings.Web.Infrastructure
{
    /// <summary>
    /// JSON through Json.NET: camelCase names and ISO dates. The newer screens use it.
    /// Older actions still return Json(...), which gives PascalCase names and /Date(...)/ values.
    /// </summary>
    public class JsonNetResult : ActionResult
    {
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            DateFormatString = "yyyy-MM-ddTHH:mm:ss",
            NullValueHandling = NullValueHandling.Include
        };

        private readonly object data;

        public JsonNetResult(object data)
        {
            this.data = data;
        }

        public override void ExecuteResult(ControllerContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException("context");
            }

            var response = context.HttpContext.Response;
            response.ContentType = "application/json";
            response.Write(JsonConvert.SerializeObject(data, Settings));
        }
    }
}
