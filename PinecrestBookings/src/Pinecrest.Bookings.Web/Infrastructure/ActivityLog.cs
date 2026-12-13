using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;

namespace Pinecrest.Bookings.Web.Infrastructure
{
    /// <summary>Appends one line per notable action to a text file under App_Data.</summary>
    public static class ActivityLog
    {
        private static readonly object Sync = new object();

        public static void Write(string message)
        {
            var line = string.Join("\t", new[]
            {
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                CurrentUser.IsSignedIn ? CurrentUser.Name : "anonymous",
                RequestInfo.IpAddress,
                HttpContext.Current != null ? HttpContext.Current.Request.RawUrl : "-",
                message
            });

            try
            {
                var path = RequestInfo.MapPath(SiteSettings.ActivityLogPath);
                lock (Sync)
                {
                    File.AppendAllText(path, line + Environment.NewLine);
                }
            }
            catch (IOException)
            {
                // The log must never break the page.
            }
        }

        public static IList<string> Tail(int lines)
        {
            var path = RequestInfo.MapPath(SiteSettings.ActivityLogPath);
            if (!File.Exists(path))
            {
                return new List<string>();
            }

            lock (Sync)
            {
                var all = File.ReadAllLines(path);
                return all.Skip(Math.Max(0, all.Length - lines)).Reverse().ToList();
            }
        }
    }
}
