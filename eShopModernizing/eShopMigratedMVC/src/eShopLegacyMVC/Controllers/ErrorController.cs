using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace eShopLegacyMVC.Controllers
{
    // Was FilterConfig's HandleErrorAttribute, which rendered Views/Shared/Error.cshtml with a 500.
    // Only the exception handler reaches it: legacy had no /Error URL, so a direct request stays a 404.
    public class ErrorController : Controller
    {
        public const string Path = "/Error";

        [Route(Path)]
        public ActionResult Index()
        {
            if (HttpContext.Features.Get<IExceptionHandlerFeature>() == null)
            {
                return NotFound();
            }
            return View("Error");
        }

        // Was IIS's error page (httpErrors) and ASP.NET's "resource cannot be found" page, which filled the body of an
        // MVC 400 or 404 that had none. Only status code pages reach it; a direct request stays a 404.
        [Route(Path + "/{code:int}")]
        public ActionResult Status(int code)
        {
            if (HttpContext.Features.Get<IStatusCodeReExecuteFeature>() == null)
            {
                return NotFound();
            }
            Response.StatusCode = code;
            ViewBag.StatusCode = code;
            ViewBag.ReasonPhrase = ReasonPhrases.GetReasonPhrase(code);
            return View("Status");
        }
    }
}
