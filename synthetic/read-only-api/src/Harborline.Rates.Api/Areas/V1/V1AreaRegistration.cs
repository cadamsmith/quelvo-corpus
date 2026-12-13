using System.Web.Http;
using System.Web.Mvc;

namespace Harborline.Rates.Api.Areas.V1
{
    public class V1AreaRegistration : AreaRegistration
    {
        public override string AreaName
        {
            get { return "V1"; }
        }

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.Routes.MapHttpRoute(
                name: "V1_Api",
                routeTemplate: "api/v1/{controller}/{action}/{id}",
                defaults: new { id = RouteParameter.Optional });
        }
    }
}
