using System.Web.Mvc;

namespace Pinecrest.Bookings.Web
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            // Everything needs a signed-in user unless the action says [AllowAnonymous].
            filters.Add(new AuthorizeAttribute());
        }
    }
}
