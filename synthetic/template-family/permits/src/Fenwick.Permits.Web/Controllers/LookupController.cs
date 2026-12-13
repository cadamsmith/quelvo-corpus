using System;
using System.Linq;
using System.Web.Mvc;
using Fenwick.Permits.Web.Data.Reference;

namespace Fenwick.Permits.Web.Controllers
{
    public class LookupController : Controller
    {
        private readonly ReferenceEntities reference;

        public LookupController(ReferenceEntities reference)
        {
            this.reference = reference;
        }

        // GET: Lookup/Address?term=Mill
        public JsonResult Address(string term)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 3)
            {
                return Json(new object[0], JsonRequestBehavior.AllowGet);
            }
            var matches = reference.usp_AddressSearch(term).Select(a => new
            {
                id = a.StreetId,
                label = a.StreetName + (a.Locality == null ? "" : ", " + a.Locality),
                ward = a.WardCode
            }).ToList();
            return Json(matches, JsonRequestBehavior.AllowGet);
        }

        // GET: Lookup/Fee?code=BASE
        public JsonResult Fee(string code)
        {
            var today = DateTime.Today;
            var fee = reference.FeeSchedules
                .Where(f => f.FeeCode == code && f.EffectiveFrom <= today && (f.EffectiveTo == null || f.EffectiveTo >= today))
                .Select(f => new { f.FeeCode, f.Description, f.Amount })
                .FirstOrDefault();
            return Json(fee, JsonRequestBehavior.AllowGet);
        }
    }
}
