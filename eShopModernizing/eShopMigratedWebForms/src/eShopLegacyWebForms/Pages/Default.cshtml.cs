using System;
using eShopLegacyWebForms.Models;
using eShopLegacyWebForms.Services;
using eShopLegacyWebForms.ViewModel;
using log4net;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace eShopLegacyWebForms
{
    // Was Default.aspx: the catalog list, at /, /Default, /Default.aspx and /Default/index/{index}/size/{size}.
    public class _Default : PageModel
    {
        private static readonly ILog _log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public const int DefaultPageIndex = 0;
        public const int DefaultPageSize = 10;

        public _Default(ICatalogService catalogService)
        {
            CatalogService = catalogService;
        }

        public ICatalogService CatalogService { get; set; }

        public PaginatedItemsViewModel<CatalogItem> Model { get; set; }

        public string PaginationNextUrl { get; private set; }
        public string PaginationNextCssClass { get; private set; }
        public string PaginationPreviousUrl { get; private set; }
        public string PaginationPreviousCssClass { get; private set; }

        public void OnGet()
        {
            if (PaginationParamsAreSet())
            {
                // Route values are strings and Convert.ToInt32 parses them, as legacy did: a non-number is a 500.
                var size = Convert.ToInt32(RouteData.Values["size"]);
                var index = Convert.ToInt32(RouteData.Values["index"]);
                Model = CatalogService.GetCatalogItemsPaginated(size, index);
                _log.Info($"Now loading... /Default.aspx?size={size}&index={index}");
            }
            else
            {
                Model = CatalogService.GetCatalogItemsPaginated(DefaultPageSize, DefaultPageIndex);
                _log.Info($"Now loading... /Default.aspx?size={DefaultPageSize}&index={DefaultPageIndex}");
            }

            ConfigurePagination();
        }

        private bool PaginationParamsAreSet()
        {
            return RouteData.Values.ContainsKey("size") && RouteData.Values.ContainsKey("index");
        }

        // Was GetRouteUrl("ProductsByPageRoute", ...) on two HyperLink controls.
        private void ConfigurePagination()
        {
            const string css = "esh-pager-item esh-pager-item--navigable";

            PaginationNextUrl = Url.Content($"~/Default/index/{Model.ActualPage + 1}/size/{Model.ItemsPerPage}");
            var pagerNextExtraStyles = Model.ActualPage < Model.TotalPages - 1 ? "" : " esh-pager-item--hidden";
            PaginationNextCssClass = css + pagerNextExtraStyles;

            PaginationPreviousUrl = Url.Content($"~/Default/index/{Model.ActualPage - 1}/size/{Model.ItemsPerPage}");
            var pagerPreviousExtraStyles = Model.ActualPage > 0 ? "" : " esh-pager-item--hidden";
            PaginationPreviousCssClass = css + pagerPreviousExtraStyles;
        }
    }
}
