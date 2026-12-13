using System.Web.Http;
using Harborline.Rates.Api.Infrastructure;

namespace Harborline.Rates.Api
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // Callers have always received JSON, whatever Accept header they send.
            config.Formatters.Remove(config.Formatters.XmlFormatter);

            config.MessageHandlers.Add(new HeaderLoggingHandler());
            config.Filters.Add(new ApiExceptionFilterAttribute());

            config.MapHttpAttributeRoutes();

            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional });
        }
    }
}
