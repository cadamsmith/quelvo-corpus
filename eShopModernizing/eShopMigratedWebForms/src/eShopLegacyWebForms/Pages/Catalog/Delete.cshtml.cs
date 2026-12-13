using System;
using eShopLegacyWebForms.Models;
using eShopLegacyWebForms.Services;
using log4net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace eShopLegacyWebForms.Catalog
{
    // Was Catalog/Delete.aspx. Page_Load ran on every request, the postback included; Delete_Click is OnPost.
    public class Delete : PageModel
    {
        private static readonly ILog _log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public Delete(ICatalogService catalogService)
        {
            CatalogService = catalogService;
        }

        public CatalogItem productToDelete { get; private set; }

        public ICatalogService CatalogService { get; set; }

        public void OnGet()
        {
            Load();
        }

        public IActionResult OnPost()
        {
            Load();
            CatalogService.RemoveCatalogItem(productToDelete);

            return LocalRedirect("~/");
        }

        private void Load()
        {
            var productId = Convert.ToInt32(RouteData.Values["id"]);
            _log.Info($"Now loading... /Catalog/Delete.aspx?id={productId}");
            productToDelete = CatalogService.FindCatalogItem(productId);
        }
    }
}
