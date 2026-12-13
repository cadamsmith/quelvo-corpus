using System;
using Marlowe.Fleet.Web.Data;
using Tidewater.Platform;

namespace Marlowe.Fleet.Web.Helpers
{
    public static class Audit
    {
        /// <summary>Adds an audit row to the context. The caller saves.</summary>
        public static void Write(FleetEntities db, string entityName, int entityId, string action, string detail = null)
        {
            db.AuditEntries.Add(new AuditEntry
            {
                EntityName = entityName,
                EntityId = entityId,
                Action = action,
                UserName = string.IsNullOrEmpty(PlatformUser.UserName) ? "system" : PlatformUser.UserName,
                OccurredOn = DateTime.Now,
                Detail = detail
            });
        }
    }
}
