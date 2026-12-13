using Microsoft.AspNetCore.Mvc;

namespace eShopLegacyMVC.Controllers.Api
{
    // MVC 5 found controllers by the "Controller" name suffix, so it never discovered this class and /api was a 404.
    // ASP.NET Core takes any public class deriving from Controller, whatever its name, and would serve /api.
    // [NonController] keeps the legacy behaviour.
    [NonController]
    [Route("api")]
    public class CatalogController2 : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            return Json(new { Message = "Hello World!" });
        }
    }
}
