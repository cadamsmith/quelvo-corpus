using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Helpers
{
    /// <summary>
    /// The two permission checks the whole application uses. Actions call them inline;
    /// there are no authorization attributes on the controllers.
    /// </summary>
    public static class Access
    {
        public const string TechnicianRole = "Fleet.Technician";
        public const string SupervisorRole = "Fleet.Supervisor";
        public const string ManagerRole = "Fleet.Manager";
        public const string StoresRole = "Fleet.Stores";

        /// <summary>Technicians, supervisors and managers may change work orders and vehicles.</summary>
        public static bool CanEdit()
        {
            return PlatformUser.HasAnyRole(TechnicianRole, SupervisorRole, ManagerRole);
        }

        /// <summary>Supervisors and managers may assign, close, retire and delete.</summary>
        public static bool CanManage()
        {
            return PlatformUser.HasAnyRole(SupervisorRole, ManagerRole);
        }
    }
}
