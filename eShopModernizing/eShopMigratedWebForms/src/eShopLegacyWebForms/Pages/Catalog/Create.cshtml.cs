using System.Collections.Generic;
using System.Linq;
using eShopLegacyWebForms.Models;
using eShopLegacyWebForms.Services;
using log4net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace eShopLegacyWebForms.Catalog
{
    // Was Catalog/Create.aspx. Create_Click is OnPost.
    public class Create : PageModel
    {
        private static readonly ILog _log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public Create(ICatalogService catalogService)
        {
            CatalogService = catalogService;
        }

        public ICatalogService CatalogService { get; set; }

        public IEnumerable<CatalogBrand> Brands { get; private set; }

        public IEnumerable<CatalogType> Types { get; private set; }

        public void OnGet()
        {
            _log.Info($"Now loading... /Catalog/Create.aspx");
            Brands = GetBrands();
            Types = GetTypes();
        }

        public IEnumerable<CatalogBrand> GetBrands()
        {
            return CatalogService.GetCatalogBrands();
        }

        public IEnumerable<CatalogType> GetTypes()
        {
            return CatalogService.GetCatalogTypes();
        }

        // No model binding on purpose: legacy read each control's text and parsed it with int.Parse and
        // decimal.Parse, so a bad number is a 500, and its validators ran only in the browser (the code checked
        // ModelState.IsValid, which nothing ever made false, not Page.IsValid), so an empty name is saved.
        public IActionResult OnPost()
        {
            _log.Info($"Now loading... /Catalog/Create.aspx");

            var catalogItem = new CatalogItem
            {
                Name = Posted("Name", ""),
                Description = Posted("Description", ""),
                CatalogBrandId = int.Parse(Posted("Brand", null) ?? GetBrands().First().Id.ToString()),
                CatalogTypeId = int.Parse(Posted("Type", null) ?? GetTypes().First().Id.ToString()),
                Price = decimal.Parse(Posted("Price", "0.00")),
                AvailableStock = int.Parse(Posted("Stock", "0")),
                RestockThreshold = int.Parse(Posted("Restock", "0")),
                MaxStockThreshold = int.Parse(Posted("Maxstock", "0"))
            };

            CatalogService.CreateCatalogItem(catalogItem);

            return LocalRedirect("~/");
        }

        // A control missing from the post kept the value it was rendered with (the markup's default here; for a
        // drop-down with nothing selected, its first item).
        private string Posted(string name, string notPosted)
        {
            return Request.Form.TryGetValue(name, out var value) ? value.ToString() : notPosted;
        }
    }
}
