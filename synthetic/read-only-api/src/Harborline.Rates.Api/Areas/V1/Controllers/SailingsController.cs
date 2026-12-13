using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Harborline.Rates.Api.Data;
using Harborline.Rates.Api.Infrastructure;

namespace Harborline.Rates.Api.Areas.V1.Controllers
{
    public class SailingsController : ApiController
    {
        // GET api/v1/sailings/next
        // Headers: X-Harborline-Origin, X-Harborline-Destination, optional X-Harborline-AsOf
        [HttpGet]
        public IEnumerable<usp_SailingsForLane_Result> Next()
        {
            var origin = RequestHeaders.GetCode(RequestHeaders.Origin);
            var destination = RequestHeaders.GetCode(RequestHeaders.Destination);
            if (origin == null || destination == null)
            {
                return new List<usp_SailingsForLane_Result>();
            }

            var from = RequestHeaders.GetDate(RequestHeaders.AsOf) ?? DateTime.Now;
            using (var db = new RatesEntities())
            {
                return db.usp_SailingsForLane(origin, destination, from).ToList();
            }
        }

        // GET api/v1/sailings/nextcutoff
        // Returns a bare date-time string, or an empty string when there is no sailing.
        [HttpGet]
        public string NextCutoff()
        {
            var first = Next().FirstOrDefault();
            return first == null ? string.Empty : first.CutoffOn.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
