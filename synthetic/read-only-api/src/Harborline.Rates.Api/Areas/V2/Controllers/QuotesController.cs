using System.Linq;
using System.Web.Http;
using Harborline.Rates.Api.Data;
using Harborline.Rates.Api.Infrastructure;

namespace Harborline.Rates.Api.Areas.V2.Controllers
{
    public class QuotesController : ApiController
    {
        // GET api/v2/quotes/price
        // Headers: X-Harborline-Origin, -Destination, -Container, optional -Quantity, -Client, -Region
        [HttpGet]
        public string Price()
        {
            var origin = RequestHeaders.GetCode(RequestHeaders.Origin);
            var destination = RequestHeaders.GetCode(RequestHeaders.Destination);
            var container = RequestHeaders.GetCode(RequestHeaders.Container);
            if (origin == null || destination == null || container == null)
            {
                return JsonText.Error("The origin, destination and container headers are required.");
            }

            var quantity = RequestHeaders.GetNumber(RequestHeaders.Quantity) ?? 1;
            if (quantity < 1 || quantity > 500)
            {
                return JsonText.Error("Quantity must be between 1 and 500.");
            }

            using (var db = new RatesEntities())
            {
                var body = db.usp_QuoteForLane_Json(
                    origin,
                    destination,
                    container,
                    quantity,
                    RequestHeaders.GetCode(RequestHeaders.Client),
                    RequestHeaders.GetCode(RequestHeaders.Region)).FirstOrDefault();

                return body ?? JsonText.Error("No tariff covers that lane and container.");
            }
        }
    }
}
