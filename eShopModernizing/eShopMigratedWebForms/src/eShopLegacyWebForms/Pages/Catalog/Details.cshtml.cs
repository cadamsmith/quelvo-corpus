using System;
using eShopLegacyWebForms.Models;
using eShopLegacyWebForms.Services;
using log4net;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace eShopLegacyWebForms.Catalog
{
    // Was Catalog/Details.aspx.
    public class Details : PageModel
    {
        private static readonly ILog _log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public Details(ICatalogService catalogService)
        {
            CatalogService = catalogService;
        }

        public CatalogItem product { get; private set; }

        public ICatalogService CatalogService { get; set; }

        public void OnGet()
        {
            // The id is read as a string and parsed, as legacy did: "abc" is a FormatException (500), and an unknown
            // id leaves product null, so the page fails with a NullReferenceException (500) while rendering.
            var productId = Convert.ToInt32(RouteData.Values["id"]);
            _log.Info($"Now loading... /Catalog/Details.aspx?id={productId}");
            product = CatalogService.FindCatalogItem(productId);
        }
    }
}
