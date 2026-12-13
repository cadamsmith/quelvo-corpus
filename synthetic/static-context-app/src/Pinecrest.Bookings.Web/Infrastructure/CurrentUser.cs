using System.Web;
using System.Web.Security;

namespace Pinecrest.Bookings.Web.Infrastructure
{
    /// <summary>
    /// Who is signed in. Static, so controllers, filters, services and views can all ask without
    /// being handed anything. It reads the current request directly.
    /// </summary>
    public static class CurrentUser
    {
        public const string Staff = "Staff";
        public const string Manager = "Manager";
        public const string Admin = "Admin";

        public static bool IsSignedIn
        {
            get
            {
                var context = HttpContext.Current;
                return context != null && context.User != null && context.User.Identity.IsAuthenticated;
            }
        }

        public static string Name
        {
            get { return IsSignedIn ? HttpContext.Current.User.Identity.Name : string.Empty; }
        }

        /// <summary>The role is carried in the sign-in ticket's user data.</summary>
        public static string Role
        {
            get
            {
                if (!IsSignedIn)
                {
                    return string.Empty;
                }

                var identity = HttpContext.Current.User.Identity as FormsIdentity;
                return identity != null ? identity.Ticket.UserData : string.Empty;
            }
        }

        public static bool IsStaff
        {
            get { return Role == Staff || Role == Manager || Role == Admin; }
        }

        public static bool IsManager
        {
            get { return Role == Manager || Role == Admin; }
        }

        public static bool IsAdmin
        {
            get { return Role == Admin; }
        }

        public static string DisplayName
        {
            get
            {
                var session = HttpContext.Current != null ? HttpContext.Current.Session : null;
                var fromSession = session != null ? session["DisplayName"] as string : null;
                return string.IsNullOrEmpty(fromSession) ? Name : fromSession;
            }
        }
    }
}
