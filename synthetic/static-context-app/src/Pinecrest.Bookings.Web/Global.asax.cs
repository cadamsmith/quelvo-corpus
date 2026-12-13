using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using Autofac;
using Autofac.Integration.Mvc;
using Pinecrest.Bookings.Web.Data;
using Pinecrest.Bookings.Web.Infrastructure;
using Pinecrest.Bookings.Web.Services;

namespace Pinecrest.Bookings.Web
{
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            var builder = new ContainerBuilder();
            builder.RegisterControllers(typeof(MvcApplication).Assembly);
            builder.RegisterType<BookingsEntities>().AsSelf().InstancePerRequest();
            builder.RegisterType<BookingService>().As<IBookingService>().InstancePerRequest();
            DependencyResolver.SetResolver(new AutofacDependencyResolver(builder.Build()));
        }

        protected void Session_Start(object sender, EventArgs e)
        {
            // Touch the session so its id stays the same for the whole visit.
            Session["StartedAt"] = DateTime.Now;
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            var error = Server.GetLastError();
            if (error != null && HttpContext.Current != null)
            {
                ActivityLog.Write("ERROR " + error.GetBaseException().Message);
            }
        }
    }
}
