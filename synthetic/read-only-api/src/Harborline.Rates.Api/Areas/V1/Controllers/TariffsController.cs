using System.Linq;
using System.Web.Http;
using Harborline.Rates.Api.Data;
using Harborline.Rates.Api.Infrastructure;

namespace Harborline.Rates.Api.Areas.V1.Controllers
{
    public class TariffsController : ApiController
    {
        // GET api/v1/tariffs/bylane
        // Headers: X-Harborline-Origin, X-Harborline-Destination, optional X-Harborline-AsOf (yyyy-MM-dd)
        [HttpGet]
        public string ByLane()
        {
            var origin = RequestHeaders.GetCode(RequestHeaders.Origin);
            var destination = RequestHeaders.GetCode(RequestHeaders.Destination);
            if (origin == null || destination == null)
            {
                return JsonText.Error("The origin and destination headers are required.");
            }

            using (var db = new RatesEntities())
            {
                // The procedure returns the whole response body as one string.
                var body = db.usp_TariffsByLane_Json(origin, destination, RequestHeaders.GetDate(RequestHeaders.AsOf)).FirstOrDefault();
                return body ?? JsonText.EmptyArray;
            }
        }

        // GET api/v1/tariffs/detail/17
        [HttpGet]
        public string Detail(int id)
        {
            using (var db = new RatesEntities())
            {
                var body = db.usp_TariffDetail_Json(id).FirstOrDefault();
                return body ?? JsonText.EmptyObject;
            }
        }
    }
}
