using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using Harborline.Rates.Api.Data;
using Harborline.Rates.Api.Infrastructure;

namespace Harborline.Rates.Api.Areas.V1.Controllers
{
    public class SurchargesController : ApiController
    {
        // GET api/v1/surcharges/forport        Header: X-Harborline-Port
        [HttpGet]
        public IHttpActionResult ForPort()
        {
            var port = RequestHeaders.GetCode(RequestHeaders.Port);
            if (port == null)
            {
                return BadRequest("The port header is required.");
            }

            using (var db = new RatesEntities())
            {
                List<usp_SurchargesForPort_Result> rows = db.usp_SurchargesForPort(port).ToList();
                return Ok(rows);
            }
        }

        // GET api/v1/surcharges/current        Header: X-Harborline-Port
        [HttpGet]
        public IHttpActionResult Current()
        {
            var port = RequestHeaders.GetCode(RequestHeaders.Port);
            if (port == null)
            {
                return BadRequest("The port header is required.");
            }

            var today = DateTime.Today;
            using (var db = new RatesEntities())
            {
                var rows = db.usp_SurchargesForPort(port)
                    .ToList()
                    .Where(s => s.EffectiveFrom <= today && (s.EffectiveTo == null || s.EffectiveTo >= today))
                    .Select(s => new { s.SurchargeCode, s.Description, s.Amount, s.CurrencyCode, s.IsPercentage });
                return Ok(rows.ToList());
            }
        }
    }
}
