using System.Web.Mvc;
using Autofac;
using Autofac.Integration.Mvc;
using Fenwick.Training.Web.Data;
using Fenwick.Training.Web.Services;

namespace Fenwick.Training.Web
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

            builder.RegisterType<TrainingEntities>().AsSelf().InstancePerRequest();
            builder.RegisterType<TrainingService>().As<ITrainingService>().InstancePerRequest();

            var container = builder.Build();
            DependencyResolver.SetResolver(new AutofacDependencyResolver(container));
        }
    }
}
