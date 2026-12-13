using System.Web;
using System.Web.Mvc;
using Pinecrest.Bookings.Web.Infrastructure;

namespace Pinecrest.Bookings.Web.Filters
{
    /// <summary>Base for the per-role attributes. The role test itself comes from the static CurrentUser.</summary>
    public abstract class RoleOnlyAttribute : AuthorizeAttribute
    {
        protected abstract bool HasRole();

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            return base.AuthorizeCore(httpContext) && HasRole();
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (!filterContext.HttpContext.User.Identity.IsAuthenticated)
            {
                base.HandleUnauthorizedRequest(filterContext);
                return;
            }

            ActivityLog.Write("Refused: " + filterContext.ActionDescriptor.ControllerDescriptor.ControllerName + "/" + filterContext.ActionDescriptor.ActionName);
            if (filterContext.HttpContext.Request.IsAjaxRequest())
            {
                filterContext.HttpContext.Response.StatusCode = 403;
                filterContext.Result = new JsonResult
                {
                    Data = new { Success = false, Message = "You do not have permission to do that." },
                    JsonRequestBehavior = JsonRequestBehavior.AllowGet
                };
            }
            else
            {
                filterContext.Result = new ViewResult { ViewName = "Forbidden" };
            }
        }
    }

    public class StaffOnlyAttribute : RoleOnlyAttribute
    {
        protected override bool HasRole()
        {
            return CurrentUser.IsStaff;
        }
    }

    public class ManagerOnlyAttribute : RoleOnlyAttribute
    {
        protected override bool HasRole()
        {
            return CurrentUser.IsManager;
        }
    }

    public class AdminOnlyAttribute : RoleOnlyAttribute
    {
        protected override bool HasRole()
        {
            return CurrentUser.IsAdmin;
        }
    }
}
