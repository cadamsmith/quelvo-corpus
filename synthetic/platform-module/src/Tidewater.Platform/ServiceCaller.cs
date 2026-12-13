using System;
using System.Collections.Specialized;
using System.Net;
using System.Text;

namespace Tidewater.Platform
{
    /// <summary>Blocking HTTP calls to the central services, with the configured timeout.</summary>
    internal static class ServiceCaller
    {
        public static string Get(string url)
        {
            using (var client = new TimeoutWebClient(PlatformConfig.ServiceTimeoutMilliseconds))
            {
                client.Encoding = Encoding.UTF8;
                client.Headers[HttpRequestHeader.Accept] = "application/json";
                client.Headers["X-Tidewater-Application"] = PlatformConfig.ApplicationCode;
                return client.DownloadString(url);
            }
        }

        public static void PostForm(string url, NameValueCollection form)
        {
            using (var client = new TimeoutWebClient(PlatformConfig.ServiceTimeoutMilliseconds))
            {
                client.Headers["X-Tidewater-Application"] = PlatformConfig.ApplicationCode;
                client.UploadValues(url, "POST", form);
            }
        }

        private sealed class TimeoutWebClient : WebClient
        {
            private readonly int timeout;

            public TimeoutWebClient(int timeout)
            {
                this.timeout = timeout;
            }

            protected override WebRequest GetWebRequest(Uri address)
            {
                var request = base.GetWebRequest(address);
                if (request != null)
                {
                    request.Timeout = timeout;
                }

                return request;
            }
        }
    }
}
