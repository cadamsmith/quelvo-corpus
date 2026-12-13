using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace eShopLegacyWebForms
{
    // Legacy pages had no anti-forgery token; a tampered postback (ViewState, event validation) was refused with a
    // 500. The rewritten forms carry an anti-forgery token instead, and a bad one must still be a 500. Razor Pages'
    // own check answers 400, so it is switched off (Program.cs) and this one lets AntiforgeryValidationException
    // reach the error page.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class ValidateAntiForgeryTokenOrThrowAttribute : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
    {
        // The order Core's own anti-forgery filters use.
        public int Order => 1000;

        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var method = context.HttpContext.Request.Method;
            if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method))
            {
                return Task.CompletedTask;
            }
            var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
            return antiforgery.ValidateRequestAsync(context.HttpContext);
        }
    }
}
