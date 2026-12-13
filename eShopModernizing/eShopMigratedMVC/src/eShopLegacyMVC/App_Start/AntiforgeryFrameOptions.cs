using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace eShopLegacyMVC
{
    // MVC 5's Html.AntiForgeryToken() sent X-Frame-Options: SAMEORIGIN with every page that rendered a token. Core's
    // antiforgery only sends it when it issues a new antiforgery cookie, so a page that reuses the visitor's cookie
    // (Edit or Delete after Create) can be framed by another site. MIGRATION-LOG entry 26.
    public static class AntiforgeryFrameOptions
    {
        // Call after AddAntiforgery: wraps the registered IAntiforgery.
        public static IServiceCollection AddAntiforgeryFrameOptionsOnEveryToken(this IServiceCollection services)
        {
            var registered = services.Last(d => d.ServiceType == typeof(IAntiforgery));
            services.Remove(registered);
            services.Add(new ServiceDescriptor(
                typeof(IAntiforgery),
                provider => new FrameOptionsAntiforgery(
                    (IAntiforgery)ActivatorUtilities.CreateInstance(provider, registered.ImplementationType)),
                registered.Lifetime));
            return services;
        }

        private sealed class FrameOptionsAntiforgery : IAntiforgery
        {
            private readonly IAntiforgery inner;

            public FrameOptionsAntiforgery(IAntiforgery inner) => this.inner = inner;

            // Html.AntiForgeryToken() and the form helpers come through here.
            public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext)
            {
                var tokens = inner.GetAndStoreTokens(httpContext);
                if (!httpContext.Response.HasStarted && !httpContext.Response.Headers.ContainsKey(HeaderNames.XFrameOptions))
                {
                    httpContext.Response.Headers.XFrameOptions = "SAMEORIGIN";
                }

                return tokens;
            }

            public AntiforgeryTokenSet GetTokens(HttpContext httpContext) => inner.GetTokens(httpContext);

            public Task<bool> IsRequestValidAsync(HttpContext httpContext) => inner.IsRequestValidAsync(httpContext);

            public Task ValidateRequestAsync(HttpContext httpContext) => inner.ValidateRequestAsync(httpContext);

            public void SetCookieTokenAndHeader(HttpContext httpContext) => inner.SetCookieTokenAndHeader(httpContext);
        }
    }
}
