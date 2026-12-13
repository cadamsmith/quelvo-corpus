using System;
using System.Collections.Generic;
using System.Globalization;
using eShopLegacyWebForms.Models;
using eShopLegacyWebForms.Services;
using log4net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace eShopLegacyWebForms.Catalog
{
    // Was Catalog/Edit.aspx. The !IsPostBack branch of Page_Load is OnGet; Save_Click is OnPost.
    public class Edit : PageModel
    {
        private static readonly ILog _log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public Edit(ICatalogService catalogService)
        {
            CatalogService = catalogService;
        }

        public CatalogItem product { get; private set; }

        public ICatalogService CatalogService { get; set; }

        public IEnumerable<CatalogBrand> Brands { get; private set; }

        public IEnumerable<CatalogType> Types { get; private set; }

        public int SelectedBrandId { get; private set; }

        public int SelectedTypeId { get; private set; }

        public void OnGet()
        {
            var productId = Convert.ToInt32(RouteData.Values["id"]);
            _log.Info($"Now loading... /Catalog/Edit.aspx?id={productId}");
            product = CatalogService.FindCatalogItem(productId);

            Brands = CatalogService.GetCatalogBrands();
            // Was BrandDropDownList.SelectedValue = ...: an unknown id fails here (NullReferenceException, 500).
            SelectedBrandId = product.CatalogBrandId;

            Types = CatalogService.GetCatalogTypes();
            SelectedTypeId = product.CatalogTypeId;
        }

        public IEnumerable<CatalogBrand> GetBrands()
        {
            return CatalogService.GetCatalogBrands();
        }

        public IEnumerable<CatalogType> GetTypes()
        {
            return CatalogService.GetCatalogTypes();
        }

        // No model binding, for the reasons given in Create.OnPost.
        public IActionResult OnPost()
        {
            var id = Convert.ToInt32(RouteData.Values["id"]);

            // Legacy kept what the page was rendered with in ViewState. The picture name box was ReadOnly, and a
            // ReadOnly TextBox ignores what is posted for it, so the name came back from ViewState unchanged; a
            // control missing from the post kept its rendered value too. Without ViewState, both come from the
            // stored item. Legacy saved a new CatalogItem with only these fields set (PictureUri null, OnReorder
            // false) as Modified; the stored item, with the same fields set, is saved the same way.
            var catalogItem = CatalogService.FindCatalogItem(id);
            catalogItem.Name = Posted("Name", catalogItem.Name);
            catalogItem.Description = Posted("Description", catalogItem.Description);
            catalogItem.CatalogBrandId = int.Parse(Posted("BrandDropDownList", catalogItem.CatalogBrandId.ToString()));
            catalogItem.CatalogTypeId = int.Parse(Posted("TypeDropDownList", catalogItem.CatalogTypeId.ToString()));
            catalogItem.Price = decimal.Parse(Posted("Price", catalogItem.Price.ToString(CultureInfo.CurrentCulture)));
            catalogItem.AvailableStock = int.Parse(Posted("Stock", catalogItem.AvailableStock.ToString()));
            catalogItem.RestockThreshold = int.Parse(Posted("Restock", catalogItem.RestockThreshold.ToString()));
            catalogItem.MaxStockThreshold = int.Parse(Posted("Maxstock", catalogItem.MaxStockThreshold.ToString()));
            catalogItem.PictureUri = null;
            catalogItem.OnReorder = false;
            CatalogService.UpdateCatalogItem(catalogItem);

            return LocalRedirect("~/");
        }

        private string Posted(string name, string notPosted)
        {
            return Request.Form.TryGetValue(name, out var value) ? value.ToString() : notPosted;
        }
    }
}
