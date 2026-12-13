using System.Web.Mvc;
using Autofac;
using Autofac.Integration.Mvc;
using Fenwick.Permits.Web.Data;
using Fenwick.Permits.Web.Data.Reference;

namespace Fenwick.Permits.Web
{
    public static class AutofacConfig
    {
        public static void Register()
        {
            var builder = new ContainerBuilder();

            builder.RegisterControllers(typeof(MvcApplication).Assembly);
            builder.RegisterModelBinders(typeof(MvcApplication).Assembly);
            builder.RegisterModelBinderProvider();
            builder.RegisterFilterProvider();

            builder.RegisterType<PermitsEntities>().AsSelf().InstancePerRequest();
            builder.RegisterType<ReferenceEntities>().AsSelf().InstancePerRequest();

            var container = builder.Build();
            DependencyResolver.SetResolver(new AutofacDependencyResolver(container));
        }
    }
}
