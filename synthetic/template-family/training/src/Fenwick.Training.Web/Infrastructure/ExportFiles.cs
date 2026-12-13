using System;
using System.IO;
using System.Text;
using System.Web;

namespace Fenwick.Training.Web.Infrastructure
{
    /// <summary>Writes CSV exports under the configured export folder. Part of the Fenwick starter.</summary>
    public static class ExportFiles
    {
        public static string Write(string prefix, string csv)
        {
            var folder = HttpContext.Current.Server.MapPath(AppSettings.ExportFolder);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, prefix + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");
            File.WriteAllText(path, csv, Encoding.UTF8);
            return path;
        }

        public static string Quote(object value)
        {
            var text = value == null ? "" : Convert.ToString(value);
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }
}
