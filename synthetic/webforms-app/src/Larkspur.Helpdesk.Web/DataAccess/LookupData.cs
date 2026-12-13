using System;
using System.Data;
using System.Web;
using System.Web.Caching;

namespace Larkspur.Helpdesk.Web.DataAccess
{
    /// <summary>Categories and staff change rarely, so both lists are kept in the application cache.</summary>
    public static class LookupData
    {
        private const string CategoriesKey = "Lookup.Categories";
        private const string StaffKey = "Lookup.Staff";

        public static DataTable ActiveCategories()
        {
            return Cached(CategoriesKey, () => Db.Table("SELECT CategoryId, Name FROM dbo.Category WHERE IsActive = 1 ORDER BY Name"));
        }

        public static DataTable ActiveStaff()
        {
            return Cached(StaffKey, () => Db.Table("SELECT StaffId, DisplayName, Role FROM dbo.Staff WHERE IsActive = 1 ORDER BY DisplayName"));
        }

        public static void Forget()
        {
            HttpRuntime.Cache.Remove(CategoriesKey);
            HttpRuntime.Cache.Remove(StaffKey);
        }

        private static DataTable Cached(string key, Func<DataTable> load)
        {
            var table = HttpRuntime.Cache[key] as DataTable;
            if (table == null)
            {
                table = load();
                HttpRuntime.Cache.Insert(key, table, null, DateTime.UtcNow.AddMinutes(20), Cache.NoSlidingExpiration);
            }

            return table;
        }
    }
}
