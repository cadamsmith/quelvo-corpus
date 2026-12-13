using System.Web.Http;
using System.Web.Mvc;

namespace Harborline.Rates.Api.Areas.V2
{
    public class V2AreaRegistration : AreaRegistration
    {
        public override string AreaName
        {
            get { return "V2"; }
        }

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.Routes.MapHttpRoute(
                name: "V2_Api",
                routeTemplate: "api/v2/{controller}/{action}/{id}",
                defaults: new { id = RouteParameter.Optional });
        }
    }
}
