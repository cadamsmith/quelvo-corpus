namespace Harborline.Rates.Api.Infrastructure
{
    /// <summary>Small hand-built JSON bodies for the cases the stored procedures do not cover.</summary>
    public static class JsonText
    {
        public const string EmptyArray = "[]";
        public const string EmptyObject = "{}";

        public static string Error(string message)
        {
            return "{\"error\":\"" + message.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}";
        }
    }
}
