using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Web.Http;
using Harborline.Rates.Api.Data;
using Harborline.Rates.Api.Infrastructure;

namespace Harborline.Rates.Api.Areas.V2.Controllers
{
    /// <summary>
    /// Version 2 sends the procedure's JSON as the body itself, with a JSON content type.
    /// Version 1 returns it as a string, which the formatter quotes and escapes.
    /// </summary>
    public class LaneTariffsController : ApiController
    {
        // GET api/v2/lanetariffs/search
        [HttpGet]
        public HttpResponseMessage Search()
        {
            var origin = RequestHeaders.GetCode(RequestHeaders.Origin);
            var destination = RequestHeaders.GetCode(RequestHeaders.Destination);
            if (origin == null || destination == null)
            {
                return Raw(HttpStatusCode.BadRequest, JsonText.Error("The origin and destination headers are required."));
            }

            using (var db = new RatesEntities())
            {
                var body = db.usp_TariffsByLane_Json(origin, destination, RequestHeaders.GetDate(RequestHeaders.AsOf)).FirstOrDefault();
                return Raw(HttpStatusCode.OK, body ?? JsonText.EmptyArray);
            }
        }

        // GET api/v2/lanetariffs/detail/17
        [HttpGet]
        public HttpResponseMessage Detail(int id)
        {
            using (var db = new RatesEntities())
            {
                var body = db.usp_TariffDetail_Json(id).FirstOrDefault();
                return body == null
                    ? Raw(HttpStatusCode.NotFound, JsonText.Error("No tariff has that id."))
                    : Raw(HttpStatusCode.OK, body);
            }
        }

        private HttpResponseMessage Raw(HttpStatusCode status, string json)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }
}
