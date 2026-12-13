using eShopLegacy.Utilities;
using eShopLegacyMVC.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace eShopLegacyMVC.Controllers.WebApi
{
    // Was a Web API 2 ApiController; see BrandsController for the route.
    [SkipStatusCodePages] // Web API 2 set TrySkipIisCustomErrors: its empty 404s stayed empty.
    [ResponseCache(Location = ResponseCacheLocation.None)] // Web API 2 sent Cache-Control: no-cache and Pragma: no-cache.
    [Route("api/files")]
    public class FilesController : ControllerBase
    {
        private ICatalogService _service;

        public FilesController(ICatalogService service)
        {
            _service = service;
        }

        // GET api/<controller>
        // Still a BinaryFormatter payload, byte for byte as legacy sends it (quelvo ADR 0014; compared in CI).
        [HttpGet]
        public async Task Get()
        {
            // Legacy called ToList(). On .NET Framework that added the items one by one, which leaves the list with an
            // 8-slot array and _version 5; on .NET 10 it sizes the list exactly (5 slots, _version 1). BinaryFormatter
            // writes those private fields, so the list is built the old way to keep the payload's bytes.
            var brands = new List<BrandDTO>();
            foreach (var b in _service.GetCatalogBrands())
            {
                brands.Add(new BrandDTO
                {
                    Id = b.Id,
                    Brand = b.Brand
                });
            }
            var serializer = new Serializing();
            using (var stream = serializer.SerializeBinary(brands))
            {
                Response.StatusCode = 200;
                // Legacy's StreamContent had no Content-Type, and ASP.NET filled in its default.
                Response.ContentType = "text/html";
                Response.ContentLength = stream.Length;
                await stream.CopyToAsync(Response.Body);
            }
        }

        [Serializable]
        public class BrandDTO
        {
            public int Id { get; set; }
            public string Brand { get; set; }
        }
    }
}
