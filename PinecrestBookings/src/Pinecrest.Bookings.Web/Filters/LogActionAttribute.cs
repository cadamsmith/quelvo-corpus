using System.Web.Mvc;
using Pinecrest.Bookings.Web.Infrastructure;

namespace Pinecrest.Bookings.Web.Filters
{
    /// <summary>Writes a line to the activity log after the action has run.</summary>
    public class LogActionAttribute : ActionFilterAttribute
    {
        private readonly string description;

        public LogActionAttribute(string description)
        {
            this.description = description;
        }

        public override void OnActionExecuted(ActionExecutedContext filterContext)
        {
            if (filterContext.Exception == null)
            {
                ActivityLog.Write(description);
            }
        }
    }
}
