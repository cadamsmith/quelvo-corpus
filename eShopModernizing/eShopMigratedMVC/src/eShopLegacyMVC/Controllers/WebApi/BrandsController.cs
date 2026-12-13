using eShopLegacyMVC.Services;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace eShopLegacyMVC.Controllers.WebApi
{
    // Was a Web API 2 ApiController on the "api/{controller}/{id}" route, with actions picked by HTTP verb.
    // The route is now an attribute, so the MVC route cannot reach these actions (it could not in legacy either).
    // No [ApiController]: it would add automatic 400s and ProblemDetails bodies that Web API 2 never sent.
    [SkipStatusCodePages] // Web API 2 set TrySkipIisCustomErrors: its empty 404s stayed empty.
    [ResponseCache(Location = ResponseCacheLocation.None)] // Web API 2 sent Cache-Control: no-cache and Pragma: no-cache.
    [Route("api/brands")]
    public class BrandsController : ControllerBase
    {
        private ICatalogService _service;

        public BrandsController(ICatalogService service)
        {
            _service = service;
        }

        // GET api/<controller>
        [HttpGet]
        public IEnumerable<Models.CatalogBrand> Get()
        {
            var brands = _service.GetCatalogBrands();
            return brands;
        }

        // GET api/<controller>/5
        [HttpGet("{id}")]
        public IActionResult Get(int id)
        {
            var brands = _service.GetCatalogBrands();
            var brand = brands.FirstOrDefault(x => x.Id == id);
            if (brand == null) return NotFound();

            return Ok(brand);
        }

        // DELETE api/<controller>/5
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var brandToDelete = _service.GetCatalogBrands().FirstOrDefault(x => x.Id == id);
            if (brandToDelete == null)
            {
                return NotFound();
            }

            // demo only - don't actually delete
            return Ok();
        }
    }
}
