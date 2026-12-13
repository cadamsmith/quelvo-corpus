using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Harborline.Rates.Api.Data;

namespace Harborline.Rates.Api.Areas.V1.Controllers
{
    public class PortsController : ApiController
    {
        // GET api/v1/ports/all
        // Returned through the default JSON formatter, so property names are the column names as generated.
        [HttpGet]
        public IEnumerable<usp_PortList_Result> All()
        {
            using (var db = new RatesEntities())
            {
                return db.usp_PortList().ToList();
            }
        }

        // GET api/v1/ports/codes
        [HttpGet]
        public string Codes()
        {
            using (var db = new RatesEntities())
            {
                return string.Join(",", db.usp_PortList().Select(p => p.PortCode.Trim()));
            }
        }
    }
}
