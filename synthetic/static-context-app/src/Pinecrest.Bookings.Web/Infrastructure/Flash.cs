using System.Web;

namespace Pinecrest.Bookings.Web.Infrastructure
{
    /// <summary>A one-time message kept in session until the next page shows it.</summary>
    public static class Flash
    {
        private const string Key = "Flash.Message";
        private const string KindKey = "Flash.Kind";

        public static void Success(string message)
        {
            Set(message, "success");
        }

        public static void Error(string message)
        {
            Set(message, "error");
        }

        public static string Take(out string kind)
        {
            var session = HttpContext.Current.Session;
            var message = session[Key] as string;
            kind = session[KindKey] as string ?? "success";
            session.Remove(Key);
            session.Remove(KindKey);
            return message;
        }

        private static void Set(string message, string kind)
        {
            HttpContext.Current.Session[Key] = message;
            HttpContext.Current.Session[KindKey] = kind;
        }
    }
}
