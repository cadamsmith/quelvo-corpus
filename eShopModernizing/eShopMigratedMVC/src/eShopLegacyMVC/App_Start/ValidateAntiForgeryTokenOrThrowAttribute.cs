using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace eShopLegacyMVC
{
    // MVC 5's [ValidateAntiForgeryToken] threw HttpAntiForgeryException, so a post without a valid token was a 500.
    // Core's attribute answers 400 instead. This one lets AntiforgeryValidationException escape to the
    // exception handler, which keeps the 500.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class ValidateAntiForgeryTokenOrThrowAttribute : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
    {
        // The order Core's own ValidateAntiForgeryTokenAttribute uses.
        public int Order => 1000;

        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            return antiforgery.ValidateRequestAsync(context.HttpContext);
        }
    }
}
