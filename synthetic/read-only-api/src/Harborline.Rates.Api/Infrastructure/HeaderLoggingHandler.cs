using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Harborline.Rates.Api.Infrastructure
{
    /// <summary>Traces which Harborline headers each call carried, and how long it took.</summary>
    public class HeaderLoggingHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var response = await base.SendAsync(request, cancellationToken);
            watch.Stop();

            var headers = request.Headers
                .Where(h => h.Key.StartsWith("X-Harborline-"))
                .Select(h => h.Key + "=" + string.Join(",", h.Value));

            Trace.TraceInformation(
                "{0} {1} -> {2} in {3} ms [{4}]",
                request.Method,
                request.RequestUri.AbsolutePath,
                (int)response.StatusCode,
                watch.ElapsedMilliseconds,
                string.Join("; ", headers));

            response.Headers.Add("X-Harborline-Elapsed-Ms", watch.ElapsedMilliseconds.ToString());
            return response;
        }
    }
}
