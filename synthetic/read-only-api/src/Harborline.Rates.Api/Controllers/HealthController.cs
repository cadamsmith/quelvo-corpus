using System;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Web.Http;
using Harborline.Rates.Api.Data;

namespace Harborline.Rates.Api.Controllers
{
    public class HealthController : ApiController
    {
        // GET api/health
        public object Get()
        {
            return new
            {
                Status = "ok",
                Version = Assembly.GetExecutingAssembly().GetName().Version.ToString(),
                Environment = ConfigurationManager.AppSettings["Harborline:Environment"],
                ServerTime = DateTime.Now
            };
        }

        // GET api/health/database
        [HttpGet]
        [Route("api/health/database")]
        public string Database()
        {
            using (var db = new RatesEntities())
            {
                return "ports:" + db.usp_PortList().Count();
            }
        }
    }
}
